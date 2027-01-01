using System.Text.Json;
using System.Text.Json.Serialization;
using Forebears.Generator.Model;

namespace Forebears.Generator.Settings;

public static class SettingsReader
{
    /// <summary>The site has a colour, and styles for choosing a side, for this many.</summary>
    private const int MostBranches = 4;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static SiteSettings ReadFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new UserFacingException($"The settings file was not found: {path}");
        }

        return Parse(File.ReadAllText(path));
    }

    public static SiteSettings Parse(string json)
    {
        SiteSettings? settings;
        try
        {
            settings = JsonSerializer.Deserialize<SiteSettings>(json, SerializerOptions);
        }
        catch (JsonException exception)
        {
            throw new UserFacingException($"The settings file could not be read. {exception.Message}");
        }

        if (settings is null)
        {
            throw new UserFacingException("The settings file is empty.");
        }

        ThrowIfAny(FindProblems(settings));
        return settings;
    }

    /// <summary>Stops if a person named in the settings is not in the export.</summary>
    public static void CheckPeopleExist(SiteSettings settings, FamilyTree tree)
    {
        var knownIds = tree.People.Select(person => person.GrampsId).ToHashSet();
        var problems = settings.Branches
            .Where(branch => !knownIds.Contains(branch.StartingPersonGrampsId))
            .Select(branch => $"The starting person for \"{branch.DisplayName}\", {branch.StartingPersonGrampsId}, is not in the export.")
            .ToList();

        // The home page opens with these people, so there must be something to show.
        var privateIds = tree.People.Where(person => person.IsPrivate).Select(person => person.GrampsId).ToHashSet();
        problems.AddRange(settings.Branches
            .Where(branch => privateIds.Contains(branch.StartingPersonGrampsId))
            .Select(branch => $"The starting person for \"{branch.DisplayName}\", {branch.StartingPersonGrampsId}, is marked private. Choose someone else as its \"startingPersonGrampsId\"."));

        if (!knownIds.Contains(settings.DefaultPersonGrampsId))
        {
            problems.Add($"The default person, {settings.DefaultPersonGrampsId}, is not in the export.");
        }

        ThrowIfAny(problems);
    }

    private static List<string> FindProblems(SiteSettings settings)
    {
        var problems = new List<string>();

        if (settings.Branches is null || settings.Branches.Count == 0)
        {
            problems.Add("\"branches\" must list at least one branch.");
        }
        else if (settings.Branches.Count > MostBranches)
        {
            problems.Add($"\"branches\" can list at most {MostBranches} branches.");
        }
        else
        {
            foreach (var branch in settings.Branches)
            {
                if (branch is null || string.IsNullOrWhiteSpace(branch.DisplayName))
                {
                    problems.Add("Every branch needs a \"displayName\".");
                    continue;
                }

                if (branch.GrampsTags is null || branch.GrampsTags.Count == 0 || branch.GrampsTags.Any(string.IsNullOrWhiteSpace))
                {
                    problems.Add($"\"{branch.DisplayName}\" needs at least one name in \"grampsTags\", and none may be blank.");
                }

                if (string.IsNullOrWhiteSpace(branch.StartingPersonGrampsId))
                {
                    problems.Add($"\"{branch.DisplayName}\" needs a \"startingPersonGrampsId\".");
                }

                if (branch.Colour is not null && LineColours.Find(branch.Colour) is null)
                {
                    problems.Add($"\"{branch.DisplayName}\" has a \"colour\" that the site does not have. Choose from {LineColours.Names}.");
                }
            }

            var usableBranches = settings.Branches.Where(branch => branch?.DisplayName is not null).ToList();

            problems.AddRange(usableBranches
                .GroupBy(branch => branch.DisplayName)
                .Where(group => group.Count() > 1)
                .Select(group => $"More than one branch is called \"{group.Key}\"."));

            problems.AddRange(usableBranches
                .GroupBy(branch => LineColours.Find(branch.Colour))
                .Where(group => group.Key is not null && group.Count() > 1)
                .Select(group => $"More than one branch has the colour \"{group.Key.ToString()!.ToLowerInvariant()}\"."));

            problems.AddRange(usableBranches
                .Where(branch => branch.GrampsTags is not null)
                .SelectMany(branch => branch.GrampsTags.Distinct())
                .GroupBy(tag => tag)
                .Where(group => group.Count() > 1)
                .Select(group => $"The tag \"{group.Key}\" is used by more than one branch."));
        }

        if (string.IsNullOrWhiteSpace(settings.DefaultPersonGrampsId))
        {
            problems.Add("\"defaultPersonGrampsId\" is missing.");
        }

        if (settings.AssumeLivingIfBornWithinYears is < 1 or > 200)
        {
            problems.Add("\"assumeLivingIfBornWithinYears\" must be between 1 and 200.");
        }

        if (settings.CorrectionsEmailAddress?.Contains('@') != true)
        {
            problems.Add("\"correctionsEmailAddress\" must be an email address.");
        }

        return problems;
    }

    private static void ThrowIfAny(List<string> problems)
    {
        if (problems.Count > 0)
        {
            throw new UserFacingException("Please fix the settings file:\n" + string.Join("\n", problems.Select(problem => $"- {problem}")));
        }
    }
}
