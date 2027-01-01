// Only the parts of Leaflet that map.ts uses. The library itself is in assets/leaflet.

declare namespace L {
  type Point = [number, number];

  interface Layer {
    addTo(map: Map): this;
    remove(): this;
  }

  interface Marker extends Layer {
    bindPopup(content: HTMLElement, options?: { maxWidth?: number; maxHeight?: number }): this;
    getElement(): HTMLElement | undefined;
    on(events: string, handler: (event: { target: Marker }) => void): this;
  }

  interface Bounds {
    getCenter(): Position;
  }

  interface Position {
    lat: number;
    lng: number;
  }

  interface Map {
    getZoom(): number;
    getBoundsZoom(bounds: Bounds, inside: boolean, padding: Point): number;
    setView(center: Position, zoom: number): this;
    project(point: Point): { x: number; y: number };
    fitBounds(points: Point[], options?: { padding?: Point; maxZoom?: number }): this;
    on(events: string, handler: () => void): this;
    attributionControl: { setPrefix(prefix: string | false): void };
    scrollWheelZoom: { enable(): void; disable(): void };
  }

  function latLngBounds(points: Point[]): Bounds;

  function map(element: HTMLElement, options?: {
    maxZoom?: number;
    scrollWheelZoom?: boolean;
    zoomControl?: boolean;
    zoomAnimation?: boolean;
    fadeAnimation?: boolean;
    markerZoomAnimation?: boolean;
    inertia?: boolean;
  }): Map;

  const control: { zoom(options: { position: "bottomleft" }): Layer };

  function tileLayer(address: string, options?: { maxZoom?: number; attribution?: string; referrerPolicy?: ReferrerPolicy }): Layer;

  function marker(position: Point | Position, options?: { icon?: unknown; riseOnHover?: boolean; interactive?: boolean; keyboard?: boolean }): Marker;

  function divIcon(options: { className: string; html: HTMLElement | ""; iconSize: Point; iconAnchor: Point; popupAnchor: Point }): unknown;
}
