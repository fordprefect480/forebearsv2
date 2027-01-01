// Decides which pins on the map of a life are too close together to show on their own.

interface ScreenPoint {
  x: number;
  y: number;
}

/**
 * Puts each pin in the nearest group whose middle is within the distance, or else in a new one. Returns the positions of
 * the pins in each group, so a pin with room around it is in a group of its own.
 */
function groupPins(points: ScreenPoint[], distance: number): number[][] {
  const groups: { x: number; y: number; pins: number[] }[] = [];
  points.forEach((point, index) => {
    const measure = (group: ScreenPoint): number => Math.hypot(group.x - point.x, group.y - point.y);
    const nearest = groups
      .filter(group => measure(group) < distance)
      .sort((first, second) => measure(first) - measure(second))[0];
    if (nearest === undefined) {
      groups.push({ x: point.x, y: point.y, pins: [index] });
      return;
    }

    nearest.pins.push(index);
    nearest.x += (point.x - nearest.x) / nearest.pins.length;
    nearest.y += (point.y - nearest.y) / nearest.pins.length;
  });
  return groups.map(group => group.pins);
}
