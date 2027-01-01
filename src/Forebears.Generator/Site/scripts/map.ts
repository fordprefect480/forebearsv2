// Runs on a person's page and a place's page. Draws the map of a life from the list of places beside it, so that the two
// always agree. A place's page has no list, only one pin, which the map's own element describes.

(() => {
  const TILES = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";
  const CREDIT = '© <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener noreferrer">OpenStreetMap</a> contributors';
  const PIN_WIDTH = 38;
  const PIN_HEIGHT = 48;
  const GROUP_WIDTH = 64;
  /** A circle may overlap a pin a little, because keeping them fully apart would group pins that are easy to tell apart. */
  const CLOSEST_TOGETHER = 48;
  const CLOSEST_ZOOM = 19;
  const CLOSEST_FIRST_ZOOM = 14;
  /** Shows a whole town, or a house and the town around it. */
  const ONE_PLACE_ZOOM = 13;

  const container = document.querySelector<HTMLElement>(".life-map");
  if (container === null || typeof L === "undefined") {
    return;
  }

  const isOnePlace = container.dataset.latitude !== undefined;
  const places = isOnePlace ? [container] : [...document.querySelectorAll<HTMLElement>(".life-places li[data-latitude]")];

  // Leaflet measures the space, so it must be showing first.
  container.hidden = false;
  const moves = !matchMedia("(prefers-reduced-motion: reduce)").matches;
  const map = L.map(container, {
    maxZoom: CLOSEST_ZOOM,
    scrollWheelZoom: false,
    zoomControl: false,
    zoomAnimation: moves,
    fadeAnimation: moves,
    markerZoomAnimation: moves,
    inertia: moves,
  });
  map.attributionControl.setPrefix(false);

  // Pop-ups open above their pins, so the buttons are least in the way at the bottom.
  L.control.zoom({ position: "bottomleft" }).addTo(map);

  // Someone scrolling down the page should not get stuck in the map, so the wheel zooms only once they have used it.
  map.on("click focus", () => map.scrollWheelZoom.enable());
  map.on("blur", () => map.scrollWheelZoom.disable());

  const points = places.map((place): L.Point => [Number(place.dataset.latitude), Number(place.dataset.longitude)]);
  map.fitBounds(points, { padding: [48, 48], maxZoom: isOnePlace ? ONE_PLACE_ZOOM : CLOSEST_FIRST_ZOOM });

  // OpenStreetMap must be told which site is asking. "origin" gives its address, but never whose page is open.
  L.tileLayer(TILES, { maxZoom: CLOSEST_ZOOM, attribution: CREDIT, referrerPolicy: "origin" }).addTo(map);

  // Leaves room for the margins and close button on a phone.
  const popupWidth = Math.min(400, container.clientWidth - 90);
  const pins = places.map((place, index) => {
    const icon = L.divIcon({
      className: "life-pin",
      html: "",
      iconSize: [PIN_WIDTH, PIN_HEIGHT],
      iconAnchor: [PIN_WIDTH / 2, PIN_HEIGHT],
      popupAnchor: [0, -PIN_HEIGHT + 6],
    });
    if (isOnePlace) {
      // The page already says everything about the place, so the pin is a picture with a name, not a button.
      return L.marker(points[index], { icon, interactive: false, keyboard: false }).on("add", event => {
        event.target.getElement()?.setAttribute("role", "img");
        label(event.target, place.dataset.name ?? "");
      });
    }

    return L.marker(points[index], { icon, riseOnHover: true })
      .bindPopup(copyDetails(place), { maxWidth: popupWidth, maxHeight: 260 })
      .on("add", event => label(event.target, place.querySelector(".life-place-name")?.textContent ?? ""));
  });

  let groupMarkers: L.Marker[] = [];
  showPins();
  map.on("zoomend", showPins);

  /** Shows one marker for pins that would overlap. They separate as the reader zooms in, and all do at the closest. */
  function showPins(): void {
    groupMarkers.forEach(marker => marker.remove());
    groupMarkers = [];
    const isClosest = map.getZoom() >= CLOSEST_ZOOM;
    for (const group of groupPins(points.map(point => map.project(point)), isClosest ? 0 : CLOSEST_TOGETHER)) {
      if (group.length === 1) {
        pins[group[0]].addTo(map);
        continue;
      }

      group.forEach(index => pins[index].remove());
      groupMarkers.push(createGroupMarker(group.map(index => points[index])).addTo(map));
    }
  }

  function createGroupMarker(members: L.Point[]): L.Marker {
    const bounds = L.latLngBounds(members);
    const icon = L.divIcon({
      className: "life-pin-group",
      html: writeCount(members.length),
      iconSize: [GROUP_WIDTH, GROUP_WIDTH],
      iconAnchor: [GROUP_WIDTH / 2, GROUP_WIDTH / 2],
      popupAnchor: [0, 0],
    });
    return L.marker(bounds.getCenter(), { icon, riseOnHover: true })
      .on("add", event => label(event.target, `${members.length} places close together. Zoom in to see them.`))
      .on("click", () => {
        // The marker is about to go, so a keyboard must not be left on it.
        container!.focus({ preventScroll: true });
        const closeEnough = map.getBoundsZoom(bounds, false, [GROUP_WIDTH * 1.5, GROUP_WIDTH * 1.5]);
        map.setView(bounds.getCenter(), Math.min(CLOSEST_ZOOM, Math.max(map.getZoom() + 1, closeEnough)));
      });
  }

  function label(marker: L.Marker, words: string): void {
    marker.getElement()?.setAttribute("aria-label", words);
  }

  function writeCount(count: number): HTMLElement {
    const element = document.createElement("span");
    element.textContent = String(count);
    return element;
  }

  /** A pop-up scrolls, so it has every event, with none left behind "Show more". */
  function copyDetails(place: HTMLElement): HTMLElement {
    const details = place.querySelector<HTMLElement>(".life-place")!.cloneNode(true) as HTMLElement;
    for (const folded of details.querySelectorAll("details")) {
      folded.replaceWith(...[...folded.children].filter(child => child.tagName !== "SUMMARY"));
    }

    return details;
  }
})();
