// Runs on a photo's page. A photo can be on several pages, so this shows the buttons that step through the photos of
// the page the reader came from. The arrow keys work too.

(() => {
  const albums = [...document.querySelectorAll<HTMLElement>(".photo-steps")];
  const cameFrom = new URLSearchParams(location.search).get("from");
  const shownAlbum = albums.find(album => album.dataset.from === cameFrom) ?? albums[0];
  for (const album of albums) {
    album.hidden = album !== shownAlbum;
  }

  addEventListener("keydown", event => {
    const relation = event.key === "ArrowLeft" ? "prev" : event.key === "ArrowRight" ? "next" : null;
    const hasModifier = event.altKey || event.ctrlKey || event.metaKey || event.shiftKey;
    // The arrow keys already scroll a wide scan sideways.
    const isInScan = event.target instanceof Element && event.target.closest(".large-scan") !== null;
    if (relation !== null && !hasModifier && !isInScan) {
      shownAlbum?.querySelector<HTMLAnchorElement>(`a[rel=${relation}]`)?.click();
    }
  });
})();
