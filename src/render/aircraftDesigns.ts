// Airframe outlines for each plane type and air force (nose to +x, y >= 0 half-shapes that get mirrored).
// Blue and red fly different generic designs; same length/span class per type so gameplay reads the same.
export type Pt = number[];
export type Seg = number[]; // x1, y1, x2, y2
export type Design = {
  fus: Pt[]; // fuselage half outline (touches the axis at nose and tail)
  wings: Pt[][]; // wings and tailplanes (two-tone wing shading)
  dark: Pt[][]; // engines, intakes, nozzles (part of the silhouette, painted dark)
  rad?: Pt[]; // light radome disc (part of the silhouette)
  trim: Pt[][]; // dark trim inside the body (nose cap, hatches)
  glass: Pt[];
  glint: Pt[]; // one-sided canopy highlight (written with negative y: the lit side)
  fins: Seg[]; // vertical tails seen from above: thin dark lines
  panel: Seg[]; // panel lines
  discs: Pt[]; // propeller discs: x, y, ry
  mark: Pt[]; // insignia: x, y, r
  markShape: 'circle' | 'diamond';
};
const rect = (x0: number, x1: number, y0: number, y1: number): Pt[] => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];

export const DESIGNS: Record<string, Record<'blue' | 'red', Design>> = {
  fighter: {
    // blue: single-tail cropped delta, one big nozzle
    blue: {
      fus: [[19, 0], [16, 0.9], [10, 2], [3, 2.6], [-8, 2.8], [-13, 2.2], [-16, 1.3], [-16, 0]],
      wings: [[[7, 2.4], [-5.5, 13], [-9, 13], [-10.5, 2.6]], [[-10, 2.4], [-14, 7.5], [-16.5, 7.5], [-15.5, 2]]],
      dark: [[[3.5, 2.5], [9, 2.1], [9, 3.5], [3.5, 3.3]], [[-16, 0], [-12.5, 0], [-12.5, 1.2], [-16, 1.3]]],
      trim: [[[19, 0], [16.6, 0.7], [16.6, 0]]],
      glass: [[11, 0], [8.5, 1.3], [5, 1.5], [3.6, 0.9], [4.5, 0]],
      glint: [[9, -0.2], [7, -1], [5.5, -1]],
      fins: [[-6, 0, -14, 0]],
      panel: [[12.5, 0, 12.5, 1.5], [-3, 0, -3, 2.7], [-9, 0, -9, 2.5], [-1, 8, -8, 7]],
      discs: [], mark: [[-3, 9.5, 1.2]], markShape: 'circle',
    },
    // red: twin-tail, big trapezoid wing, two nozzles
    red: {
      fus: [[19, 0], [16, 1], [10, 2.3], [2, 3.2], [-8, 3.2], [-13, 2.6], [-16, 1.8], [-16, 0]],
      wings: [[[8, 3], [-1, 14.5], [-5.5, 14.5], [-8.5, 3.4]], [[-9.5, 3], [-13.5, 8.5], [-16, 8.5], [-15.5, 3]]],
      dark: [[[6, 3], [10, 2.4], [10, 4], [6, 4]], [[-16, 0.4], [-12, 0.4], [-12, 1.9], [-16, 1.9]]],
      trim: [[[19, 0], [16.6, 0.8], [16.6, 0]]],
      glass: [[11.5, 0], [9, 1.3], [5.5, 1.6], [4.2, 0.9], [5, 0]],
      glint: [[9.5, -0.2], [7.5, -1], [6, -1]],
      fins: [[-5, 3, -14, 4]],
      panel: [[13, 0, 13, 1.4], [-2, 0, -2, 3.2], [-9, 0, -9, 3], [2, 10, -4, 9]],
      discs: [], mark: [[-3, 10.5, 1.3]], markShape: 'diamond',
    },
  },
  bomber: {
    // blue: long fuselage, swept high-aspect wing, four pods under the wing
    blue: {
      fus: [[22, 0], [20, 1.6], [15, 3], [8, 3.4], [-14, 3.4], [-21, 1.8], [-23, 1], [-23, 0]],
      wings: [[[8, 3.2], [-6, 21], [-10, 21], [-9.5, 3.4]], [[-17, 2.2], [-21, 8.5], [-23.5, 8.5], [-23, 2]]],
      dark: [rect(-2, 6.5, 5.8, 8.2), rect(-6.5, 2, 11.8, 14.2)],
      trim: [[[22, 0], [19.5, 1.2], [19.5, 0]]],
      glass: [[19, 0], [16, 1.6], [13, 1.8], [12, 0]],
      glint: [[17, -0.2], [14.5, -1.2], [13, -1.2]],
      fins: [[-13, 0, -21, 0]],
      panel: [[8, 0, 8, 3.4], [-6, 0, -6, 3.4], [-12, 0, -12, 3.4], [0, 4, -8, 20], [-3, 4, -9.5, 19]],
      discs: [], mark: [[-4, 12.5, 1.4]], markShape: 'circle',
    },
    // red: big delta, buried engines at the trailing edge, twin fins
    red: {
      fus: [[24, 0], [21, 1.5], [14, 3], [6, 3.6], [-12, 3.6], [-19, 2.4], [-20, 1.2], [-20, 0]],
      wings: [[[11, 3.4], [-11, 19.5], [-14, 19.5], [-17, 3.6]], [[-15, 2.8], [-18, 7], [-20.5, 7], [-20, 2.6]]],
      dark: [rect(-17.5, -13, 5.9, 8.1), rect(-16.5, -12, 10.4, 12.6), [[8, 3.5], [12, 3.1], [12, 4.4], [8, 4.4]]],
      trim: [[[24, 0], [21, 1], [21, 0]]],
      glass: [[20, 0], [17, 1.4], [14, 1.6], [13, 0]],
      glint: [[18, -0.2], [15.5, -1], [14, -1]],
      fins: [[-11, 3, -18, 3.4]],
      panel: [[6, 0, 6, 3.6], [-4, 0, -4, 3.6], [-10, 0, -10, 3.6], [0, 6, -9, 16]],
      discs: [], mark: [[-7, 13, 1.5]], markShape: 'diamond',
    },
  },
  scout: {
    // blue: very long straight wings, dorsal radome disc
    blue: {
      fus: [[26, 0], [21, 0.7], [14, 1.4], [-14, 1.5], [-23, 0.9], [-24.5, 0.6], [-24.5, 0]],
      wings: [[[5, 1.4], [3, 19.5], [-0.5, 19.5], [-3.5, 1.4]], [[-17, 1], [-20, 6.5], [-23, 6.5], [-23, 1]]],
      dark: [],
      rad: [[-2, 0], [-3, 1.7], [-6, 2.4], [-9, 1.7], [-10, 0]],
      trim: [[[26, 0], [23, 0.5], [23, 0]]],
      glass: [[14, 0], [10, 0.9], [7, 0.9], [8, 0]],
      glint: [[12, -0.2], [9.5, -0.6], [8.5, -0.6]],
      fins: [[-14, 0, -22, 0]],
      panel: [[-1.5, 1.5, -1.5, 19], [8, 0, 8, 1.4], [-12, 0, -12, 1.5]],
      discs: [], mark: [[0.5, 10, 1.2]], markShape: 'circle',
    },
    // red: tapered long wing with wingtip pods, V-tail, belly sensor pod
    red: {
      fus: [[27, 0], [22, 0.8], [15, 1.7], [-12, 1.7], [-22, 1.2], [-24, 0.8], [-24, 0]],
      wings: [[[6, 1.7], [4.5, 10], [2, 19.5], [-1.5, 19.5], [-3.5, 10], [-5, 1.7]], [[-16, 1.2], [-20, 5], [-23, 5.8], [-22, 1.2]]],
      dark: [rect(-4.5, 2, 18.5, 20.3)],
      trim: [[[17, 0], [13, 1.1], [9, 1.1], [8.5, 0]], [[27, 0], [24, 0.5], [24, 0]]],
      glass: [[19, 0], [17, 0.9], [14, 1.1], [13, 0]],
      glint: [[17, -0.2], [15, -0.7], [14, -0.7]],
      fins: [[-14, 1.6, -22, 5]],
      panel: [[-1, 1.7, -0.5, 19.5], [1, 0, 1, 1.7], [-12, 0, -12, 1.7]],
      discs: [], mark: [[0.5, 11, 1.3]], markShape: 'diamond',
    },
  },
  transport: {
    // blue: fat body, straight high wing, four props, T-tail
    blue: {
      fus: [[22, 0], [20.5, 2.6], [16, 5], [10, 6], [-12, 6.2], [-18, 4.5], [-23, 2.6], [-24, 1.8], [-24, 0]],
      wings: [[[7, 5.8], [5, 17.5], [-3.5, 17.5], [-4, 6.2]], [[-19, 2], [-21, 10.5], [-24.5, 10.5], [-24.5, 2]]],
      dark: [rect(-1.5, 7.5, 8.4, 10.6), rect(-2.5, 6.5, 13.4, 15.6)],
      trim: [],
      glass: [[18, 0], [15.5, 2.4], [13, 2.6], [12, 0]],
      glint: [[16.5, -0.3], [14.5, -1.8], [13, -1.8]],
      fins: [[-15, 0, -23, 0]],
      panel: [[-12, 0, -12, 6.2], [-18, 0, -18, 4.5], [8, 0, 8, 5.8], [-1, 6, -1, 17.4]],
      discs: [[8.4, 9.5, 3.2], [7.4, 14.5, 3.2]], mark: [[-1, 12, 1]], markShape: 'circle',
    },
    // red: swept wing, bulbous nose, rear ramp, H-tail
    red: {
      fus: [[22, 0], [21, 2.2], [18, 5], [12, 6.6], [-10, 6.8], [-17, 5.5], [-23, 3.2], [-24, 2.2], [-24, 0]],
      wings: [[[8, 6.4], [0, 17.5], [-4.5, 17.5], [-4, 6.8]], [[-18, 3.8], [-21.5, 9.5], [-24.5, 9.5], [-24, 3]]],
      dark: [rect(-1, 8, 8.5, 10.5), rect(-4, 4.5, 13.5, 15.5)],
      trim: [[[-15, 0], [-21, 0], [-22, 2.5], [-15, 3]]],
      glass: [[19, 0], [17, 2], [14, 2.2], [13, 0]],
      glint: [[17.5, -0.3], [15.5, -1.6], [14, -1.6]],
      fins: [[-16, 0, -24, 0], [-21.5, 9.3, -24.5, 9.3]],
      panel: [[8, 0, 8, 6.4], [-8, 0, -8, 6.8], [-2, 7, -3, 17]],
      discs: [[8.9, 9.5, 3], [5.4, 14.5, 3]], mark: [[-1.5, 12, 1]], markShape: 'diamond',
    },
  },
};
