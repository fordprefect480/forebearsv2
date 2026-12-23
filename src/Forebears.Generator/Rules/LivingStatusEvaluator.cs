using Forebears.Generator.Model;

namespace Forebears.Generator.Rules;

/// <summary>
/// Decides who must be treated as living. Anyone uncertain is living, since the opposite mistake
/// would publish a living person's details.
/// </summary>
public sealed class LivingStatusEvaluator
{
    private const int YoungestParentAge = 12;
    private const int OldestMotherAge = 60;
    private const int OldestFatherAge = 90;

    private readonly FamilyTree tree;
    private readonly DateOnly today;
    private readonly DateOnly bornBeforeThisIsDeceased;
    private readonly ILookup<Person, LifeEvent> familyEvents;
    private readonly Dictionary<Person, BirthLimit> estimates;

    /// <summary>The latest day someone could have been born, and the evidence for it.</summary>
    private sealed record BirthLimit(DateOnly Latest, string Evidence);

    private LivingStatusEvaluator(FamilyTree tree, int assumeLivingIfBornWithinYears, DateOnly today)
    {
        this.tree = tree;
        this.today = today;
        bornBeforeThisIsDeceased = today.AddYears(-assumeLivingIfBornWithinYears);
        familyEvents = tree.Families
            .SelectMany(family => family.Partners.SelectMany(partner => family.Events.Select(lifeEvent => (partner, lifeEvent))))
            .ToLookup(pair => pair.partner, pair => pair.lifeEvent);
        estimates = EstimateLatestBirths();
    }

    public static IReadOnlyDictionary<Person, LivingStatus> Evaluate(FamilyTree tree, int assumeLivingIfBornWithinYears, DateOnly today)
    {
        var evaluator = new LivingStatusEvaluator(tree, assumeLivingIfBornWithinYears, today);
        return tree.People.ToDictionary(person => person, evaluator.EvaluatePerson);
    }

    private LivingStatus EvaluatePerson(Person person)
    {
        var deathRecords = person.OwnEvents.Where(lifeEvent => lifeEvent.ProvesDeath).ToList();
        var recordedBirth = FindRecordedBirth(person);
        var isRecordedBirthOld = recordedBirth?.Date?.Latest < bornBeforeThisIsDeceased;

        // Strongest evidence first, so the report only flags people whose status rests on weaker evidence.
        if (deathRecords.FirstOrDefault(record => !record.IsPrivate && !record.IsProbate) is { } plainRecord)
        {
            return new LivingStatus(LivingStatusReason.DeathRecord, $"{plainRecord.Type.ToLowerInvariant()} record");
        }

        if (isRecordedBirthOld && !recordedBirth!.IsPrivate)
        {
            return new LivingStatus(LivingStatusReason.BornTooLongAgo, $"born {recordedBirth.Date!.Text}");
        }

        if (deathRecords.Count > 0)
        {
            var record = deathRecords.FirstOrDefault(candidate => !candidate.IsPrivate)
                ?? deathRecords.FirstOrDefault(candidate => !candidate.IsProbate)
                ?? deathRecords[0];
            var privacy = record.IsPrivate ? "private " : "";
            return new LivingStatus(
                LivingStatusReason.DeathRecord,
                $"{privacy}{record.Type.ToLowerInvariant()} record",
                ReliesOnPrivateRecord: record.IsPrivate,
                ReliesOnProbate: deathRecords.All(candidate => candidate.IsProbate));
        }

        if (recordedBirth is not null)
        {
            var birthText = $"born {recordedBirth.Date!.Text}";
            return isRecordedBirthOld
                ? new LivingStatus(LivingStatusReason.BornTooLongAgo, $"{birthText} (private record)", ReliesOnPrivateRecord: true)
                : new LivingStatus(LivingStatusReason.BornRecently, birthText);
        }

        return EvaluateFromEstimate(person);
    }

    private LivingStatus EvaluateFromEstimate(Person person)
    {
        // A limit in the future says nothing about whether the person has been born long enough ago.
        if (!estimates.TryGetValue(person, out var estimate) || estimate.Latest >= today)
        {
            return new LivingStatus(LivingStatusReason.NotEnoughEvidence, "no dates for them or their relatives that help");
        }

        var explanation = $"born by {estimate.Latest.Year}, estimated from {estimate.Evidence}";
        var bornAfter = BirthEvents(person).FirstOrDefault(birth => birth.Date?.Earliest > estimate.Latest);
        if (bornAfter is not null)
        {
            return new LivingStatus(LivingStatusReason.ConflictingEvidence, $"recorded as born {bornAfter.Date!.Text}, but {explanation}");
        }

        return estimate.Latest < bornBeforeThisIsDeceased
            ? new LivingStatus(LivingStatusReason.EstimatedBornTooLongAgo, explanation)
            : new LivingStatus(LivingStatusReason.EstimatedBornRecently, explanation);
    }

    private static IEnumerable<LifeEvent> BirthEvents(Person person) => person.OwnEvents.Where(lifeEvent => lifeEvent.IsBirth);

    /// <summary>If several births are recorded, the latest is used, as that is the safer choice.</summary>
    private static LifeEvent? FindRecordedBirth(Person person) =>
        BirthEvents(person).Where(birth => birth.Date?.Latest is not null).MaxBy(birth => birth.Date!.Latest);

    /// <summary>
    /// Starts from people with dates of their own, then passes limits between birth parents and children
    /// until nothing improves. A recorded birth date is never replaced by an estimate.
    /// </summary>
    private Dictionary<Person, BirthLimit> EstimateLatestBirths()
    {
        var limits = new Dictionary<Person, BirthLimit>();
        var peopleWithRecordedBirth = new HashSet<Person>();
        foreach (var person in tree.People)
        {
            if (FindRecordedBirth(person) is { } birth)
            {
                peopleWithRecordedBirth.Add(person);
                limits[person] = new BirthLimit(birth.Date!.Latest!.Value, "their birth date");
            }
            else if (person.OwnEvents.Concat(familyEvents[person])
                .Where(lifeEvent => lifeEvent.Date?.Latest is not null)
                .MinBy(lifeEvent => lifeEvent.Date!.Latest) is { } earliestEvent)
            {
                limits[person] = new BirthLimit(
                    earliestEvent.Date!.Latest!.Value,
                    $"their {earliestEvent.Type.ToLowerInvariant()} event ({earliestEvent.Date.Text})");
            }
        }

        var birthLinks = tree.ParentLinks.Where(link => link.IsBirth).ToList();
        var linksByPerson = birthLinks
            .SelectMany(link => new[] { (Person: link.Child, Link: link), (Person: link.Parent, Link: link) })
            .ToLookup(pair => pair.Person, pair => pair.Link);
        var changedPeople = new Queue<Person>(limits.Keys);

        while (changedPeople.TryDequeue(out var person))
        {
            var latest = limits[person].Latest;
            foreach (var link in linksByPerson[person])
            {
                if (link.Child == person)
                {
                    Improve(link.Parent, AddYearsSafely(latest, -YoungestParentAge), $"their child {person}");
                }
                else
                {
                    var oldestAge = person.Gender == Gender.Female ? OldestMotherAge : OldestFatherAge;
                    Improve(link.Child, AddYearsSafely(latest, oldestAge), $"their parent {person}");
                }
            }
        }

        return limits;

        void Improve(Person relative, DateOnly latest, string evidence)
        {
            var isImprovement = !limits.TryGetValue(relative, out var current) || latest < current.Latest;
            if (isImprovement && !peopleWithRecordedBirth.Contains(relative))
            {
                limits[relative] = new BirthLimit(latest, evidence);
                changedPeople.Enqueue(relative);
            }
        }
    }

    private static DateOnly AddYearsSafely(DateOnly date, int years)
    {
        var year = date.Year + years;
        return year < 1 ? DateOnly.MinValue : year > 9999 ? DateOnly.MaxValue : date.AddYears(years);
    }
}
