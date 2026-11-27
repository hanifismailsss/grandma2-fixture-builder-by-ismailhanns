export const ATTRIBUTE_LIBRARY = [
  // 1. Dimmer & Intensity
  { key: 'dimmer',       label: 'Dimmer',                     ma2Id: 'DIM',                feature: 'DIMMER',   preset: 'DIMMER',   category: 'dimmer',     def: 0,   hl: 255 },
  { key: 'dim2',         label: 'Dimmer 2',                   ma2Id: 'DIM2',               feature: 'DIMMER',   preset: 'DIMMER',   category: 'dimmer',     def: 0,   hl: 255 },
  { key: 'dim_virtual',  label: 'Virtual Dimmer',             ma2Id: 'DIM_VIRTUAL',        feature: 'DIMMER',   preset: 'DIMMER',   category: 'dimmer',     def: 0,   hl: 255 },
  { key: 'dim_fine',     label: 'Dimmer Fine',                ma2Id: 'DIM_FINE',           feature: 'DIMMER',   preset: 'DIMMER',   category: 'dimmer',     def: 0,   hl: 0 },
  { key: 'dim_curve',    label: 'Dimmer Curve',               ma2Id: 'CURVE',              feature: 'DIMMER',   preset: 'DIMMER',   category: 'dimmer',     def: 0,   hl: 0 },
  { key: 'dim_speed',    label: 'Dimmer Speed',               ma2Id: 'DIMMERMSPEED',       feature: 'DIMMER',   preset: 'DIMMER',   category: 'dimmer',     def: 0,   hl: 0 },

  // 2. Position & Movement
  { key: 'pan',          label: 'Pan',                        ma2Id: 'PAN',                feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 128, hl: 128 },
  { key: 'pan_fine',     label: 'Pan Fine',                   ma2Id: 'PAN_FINE',           feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 0,   hl: 0 },
  { key: 'tilt',         label: 'Tilt',                       ma2Id: 'TILT',               feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 128, hl: 128 },
  { key: 'tilt_fine',    label: 'Tilt Fine',                  ma2Id: 'TILT_FINE',          feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 0,   hl: 0 },
  { key: 'pos_speed',    label: 'Position Speed / P/T Speed', ma2Id: 'POSITIONMSPEED',     feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 0,   hl: 0 },
  { key: 'pos_mode',     label: 'Position Mode',              ma2Id: 'POSITIONMODE',       feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 0,   hl: 0 },
  { key: 'xyz_x',        label: 'XYZ Stage X',                ma2Id: 'XYZ_X',              feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 128, hl: 128 },
  { key: 'xyz_y',        label: 'XYZ Stage Y',                ma2Id: 'XYZ_Y',              feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 128, hl: 128 },
  { key: 'xyz_z',        label: 'XYZ Stage Z',                ma2Id: 'XYZ_Z',              feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 128, hl: 128 },
  { key: 'pan_rotate',   label: 'Pan Rotate',                 ma2Id: 'PANROTATE',          feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 0,   hl: 0 },
  { key: 'tilt_rotate',  label: 'Tilt Rotate',                ma2Id: 'TILTROTATE',         feature: 'POSITION', preset: 'POSITION', category: 'position',   def: 0,   hl: 0 },

  // 3. Color
  { key: 'color_r',      label: 'Color R / Red',              ma2Id: 'COLORRGB1',          feature: 'COLORRGB', preset: 'COLOR',    category: 'color',      def: 255, hl: 255 },
  { key: 'color_g',      label: 'Color G / Green',            ma2Id: 'COLORRGB2',          feature: 'COLORRGB', preset: 'COLOR',    category: 'color',      def: 255, hl: 255 },
  { key: 'color_b',      label: 'Color B / Blue',             ma2Id: 'COLORRGB3',          feature: 'COLORRGB', preset: 'COLOR',    category: 'color',      def: 255, hl: 255 },
  { key: 'color_w',      label: 'Color W / White',            ma2Id: 'COLORRGB4',          feature: 'COLORRGB', preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'color_a',      label: 'Color Amber',                ma2Id: 'COLORRGB5',          feature: 'COLORRGB', preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'color_uv',     label: 'Color UV',                   ma2Id: 'COLORRGB6',          feature: 'COLORRGB', preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'color_lime',   label: 'Color Lime',                 ma2Id: 'COLORRGB7',          feature: 'COLORRGB', preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'color_c',      label: 'Color Cyan',                 ma2Id: 'COLORRGB8',          feature: 'COLORRGB', preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'color_m',      label: 'Color Magenta',              ma2Id: 'COLORRGB9',          feature: 'COLORRGB', preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'color_y',      label: 'Color Yellow',               ma2Id: 'COLORRGB10',         feature: 'COLORRGB', preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'color_wheel1', label: 'Color Wheel 1',              ma2Id: 'COLOR1',             feature: 'COLOR1',   preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'color_wheel2', label: 'Color Wheel 2',              ma2Id: 'COLOR2',             feature: 'COLOR2',   preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'cto',          label: 'CTO / Warm Temp',            ma2Id: 'CTO',                feature: 'COLORMIX', preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'ctb',          label: 'CTB / Cool Temp',            ma2Id: 'CTB',                feature: 'COLORMIX', preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'colormixmode', label: 'Color Mix Mode',             ma2Id: 'COLORMIXMODE',       feature: 'COLORMIX', preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },
  { key: 'color_macro',  label: 'Color Macros',               ma2Id: 'COLORMACROS',        feature: 'COLOR1',   preset: 'COLOR',    category: 'color',      def: 0,   hl: 0 },

  // 4. Prism (1-4 + Pos/Rot + Comb)
  { key: 'prism1',       label: 'Prism 1',                    ma2Id: 'PRISMA1',            feature: 'BEAM1',    preset: 'BEAM',     category: 'prism',      def: 0,   hl: 0 },
  { key: 'prism1_pos',   label: 'Prism 1 Pos / Rotate',       ma2Id: 'PRISMA1_POS',        feature: 'BEAM1',    preset: 'BEAM',     category: 'prism',      def: 0,   hl: 0 },
  { key: 'prism2',       label: 'Prism 2',                    ma2Id: 'PRISMA2',            feature: 'BEAM1',    preset: 'BEAM',     category: 'prism',      def: 0,   hl: 0 },
  { key: 'prism2_pos',   label: 'Prism 2 Pos / Rotate',       ma2Id: 'PRISMA2_POS',        feature: 'BEAM1',    preset: 'BEAM',     category: 'prism',      def: 0,   hl: 0 },
  { key: 'prism3',       label: 'Prism 3',                    ma2Id: 'PRISMA3',            feature: 'BEAM1',    preset: 'BEAM',     category: 'prism',      def: 0,   hl: 0 },
  { key: 'prism3_pos',   label: 'Prism 3 Pos / Rotate',       ma2Id: 'PRISMA3_POS',        feature: 'BEAM1',    preset: 'BEAM',     category: 'prism',      def: 0,   hl: 0 },
  { key: 'prism4',       label: 'Prism 4',                    ma2Id: 'PRISMA4',            feature: 'BEAM1',    preset: 'BEAM',     category: 'prism',      def: 0,   hl: 0 },
  { key: 'prism4_pos',   label: 'Prism 4 Pos / Rotate',       ma2Id: 'PRISMA4_POS',        feature: 'BEAM1',    preset: 'BEAM',     category: 'prism',      def: 0,   hl: 0 },
  { key: 'prism_comb',   label: 'Prism Combination / Macro',  ma2Id: 'PRISMACOMB',         feature: 'BEAM1',    preset: 'BEAM',     category: 'prism',      def: 0,   hl: 0 },

  // 5. Gobo & Animation
  { key: 'gobo1',        label: 'Gobo 1',                     ma2Id: 'GOBO1',              feature: 'GOBO1',    preset: 'GOBO',     category: 'gobo',       def: 0,   hl: 0 },
  { key: 'gobo1_pos',    label: 'Gobo 1 Pos / Rotate',        ma2Id: 'GOBO1_POS',          feature: 'GOBO1',    preset: 'GOBO',     category: 'gobo',       def: 0,   hl: 0 },
  { key: 'gobo2',        label: 'Gobo 2',                     ma2Id: 'GOBO2',              feature: 'GOBO2',    preset: 'GOBO',     category: 'gobo',       def: 0,   hl: 0 },
  { key: 'gobo2_pos',    label: 'Gobo 2 Pos / Rotate',        ma2Id: 'GOBO2_POS',          feature: 'GOBO2',    preset: 'GOBO',     category: 'gobo',       def: 0,   hl: 0 },
  { key: 'gobo3',        label: 'Gobo 3',                     ma2Id: 'GOBO3',              feature: 'GOBO3',    preset: 'GOBO',     category: 'gobo',       def: 0,   hl: 0 },
  { key: 'gobo3_pos',    label: 'Gobo 3 Pos / Rotate',        ma2Id: 'GOBO3_POS',          feature: 'GOBO3',    preset: 'GOBO',     category: 'gobo',       def: 0,   hl: 0 },
  { key: 'anim_wheel',   label: 'Animation Wheel',            ma2Id: 'ANIMATIONWHEEL',     feature: 'GOBO3',    preset: 'GOBO',     category: 'gobo',       def: 0,   hl: 0 },
  { key: 'anim_pos',     label: 'Animation Pos / Rotate',     ma2Id: 'ANIMATIONWHEEL_POS', feature: 'GOBO3',    preset: 'GOBO',     category: 'gobo',       def: 0,   hl: 0 },

  // 6. Beam, Shutter & Optics
  { key: 'shutter',      label: 'Shutter',                    ma2Id: 'SHUTTER',            feature: 'SHUTTER',  preset: 'BEAM',     category: 'beam',       def: 0,   hl: 0 },
  { key: 'strobe',       label: 'Strobe',                     ma2Id: 'STROBE',             feature: 'SHUTTER',  preset: 'BEAM',     category: 'beam',       def: 0,   hl: 0 },
  { key: 'iris',         label: 'Iris',                       ma2Id: 'IRIS',               feature: 'BEAM1',    preset: 'BEAM',     category: 'beam',       def: 0,   hl: 0 },
  { key: 'zoom',         label: 'Zoom',                       ma2Id: 'ZOOM',               feature: 'FOCUS',    preset: 'FOCUS',    category: 'beam',       def: 128, hl: 128 },
  { key: 'focus',        label: 'Focus',                      ma2Id: 'FOCUS',              feature: 'FOCUS',    preset: 'FOCUS',    category: 'beam',       def: 128, hl: 128 },
  { key: 'frost1',       label: 'Frost 1',                    ma2Id: 'FROST',              feature: 'BEAM1',    preset: 'BEAM',     category: 'beam',       def: 0,   hl: 0 },
  { key: 'frost2',       label: 'Frost 2',                    ma2Id: 'FROST2',             feature: 'BEAM1',    preset: 'BEAM',     category: 'beam',       def: 0,   hl: 0 },
  { key: 'beamshaper',   label: 'Beam Shaper',                ma2Id: 'BEAMSHAPER',         feature: 'BEAM1',    preset: 'BEAM',     category: 'beam',       def: 0,   hl: 0 },

  // 7. Shapers / Framing
  { key: 'blade1a',      label: 'Blade 1A',                   ma2Id: 'BLADE1A',            feature: 'SHAPER',   preset: 'SHAPERS',  category: 'shapers',    def: 0,   hl: 0 },
  { key: 'blade1b',      label: 'Blade 1B',                   ma2Id: 'BLADE1B',            feature: 'SHAPER',   preset: 'SHAPERS',  category: 'shapers',    def: 0,   hl: 0 },
  { key: 'blade2a',      label: 'Blade 2A',                   ma2Id: 'BLADE2A',            feature: 'SHAPER',   preset: 'SHAPERS',  category: 'shapers',    def: 0,   hl: 0 },
  { key: 'blade2b',      label: 'Blade 2B',                   ma2Id: 'BLADE2B',            feature: 'SHAPER',   preset: 'SHAPERS',  category: 'shapers',    def: 0,   hl: 0 },
  { key: 'blade3a',      label: 'Blade 3A',                   ma2Id: 'BLADE3A',            feature: 'SHAPER',   preset: 'SHAPERS',  category: 'shapers',    def: 0,   hl: 0 },
  { key: 'blade3b',      label: 'Blade 3B',                   ma2Id: 'BLADE3B',            feature: 'SHAPER',   preset: 'SHAPERS',  category: 'shapers',    def: 0,   hl: 0 },
  { key: 'blade4a',      label: 'Blade 4A',                   ma2Id: 'BLADE4A',            feature: 'SHAPER',   preset: 'SHAPERS',  category: 'shapers',    def: 0,   hl: 0 },
  { key: 'blade4b',      label: 'Blade 4B',                   ma2Id: 'BLADE4B',            feature: 'SHAPER',   preset: 'SHAPERS',  category: 'shapers',    def: 0,   hl: 0 },
  { key: 'shaper_rot',   label: 'Shaper Rotate',              ma2Id: 'SHAPERROT',          feature: 'SHAPER',   preset: 'SHAPERS',  category: 'shapers',    def: 0,   hl: 0 },

  // 8. Control & Lamp
  { key: 'lamp_control', label: 'Lamp Control',               ma2Id: 'LAMPCONTROL',        feature: 'CONTROL',  preset: 'CONTROL',  category: 'control',    def: 0,   hl: 0 },
  { key: 'reset',        label: 'Fixture Reset',              ma2Id: 'FIXTUREGLOBALRESET', feature: 'CONTROL',  preset: 'CONTROL',  category: 'control',    def: 0,   hl: 0 },
  { key: 'pt_reset',     label: 'Pan / Tilt Reset',           ma2Id: 'PANTILTRESET',       feature: 'CONTROL',  preset: 'CONTROL',  category: 'control',    def: 0,   hl: 0 },
  { key: 'color_reset',  label: 'Color Reset',                ma2Id: 'COLORRESET',         feature: 'CONTROL',  preset: 'CONTROL',  category: 'control',    def: 0,   hl: 0 },
  { key: 'gobo_reset',   label: 'Gobo Reset',                 ma2Id: 'GOBORESET',          feature: 'CONTROL',  preset: 'CONTROL',  category: 'control',    def: 0,   hl: 0 },
  { key: 'beam_reset',   label: 'Beam Reset',                 ma2Id: 'BEAMRESET',          feature: 'CONTROL',  preset: 'CONTROL',  category: 'control',    def: 0,   hl: 0 },
  { key: 'control',      label: 'Control / Function',         ma2Id: 'CONTROL',            feature: 'CONTROL',  preset: 'CONTROL',  category: 'control',    def: 0,   hl: 0 },
  { key: 'macro',        label: 'Macro / Auto Program',       ma2Id: 'MACRO',              feature: 'CONTROL',  preset: 'CONTROL',  category: 'control',    def: 0,   hl: 0 },
  { key: 'dummy',        label: 'None / Dummy',               ma2Id: 'DUMMY',              feature: 'CONTROL',  preset: 'CONTROL',  category: 'control',    def: 0,   hl: 0 },

  // 9. Atmosphere & SFX (Fan & Haze)
  { key: 'haze',         label: 'Haze',                       ma2Id: 'HAZE',               feature: 'CONTROL',  preset: 'CONTROL',  category: 'atmosphere', def: 0,   hl: 0 },
  { key: 'fan',          label: 'Fan / Blower',               ma2Id: 'FAN',                feature: 'CONTROL',  preset: 'CONTROL',  category: 'atmosphere', def: 0,   hl: 0 },
  { key: 'fan2',         label: 'Fan 2 / Cooling',            ma2Id: 'FAN2',               feature: 'CONTROL',  preset: 'CONTROL',  category: 'atmosphere', def: 0,   hl: 0 },
  { key: 'fog',          label: 'Fog / Smoke',                ma2Id: 'FOG',                feature: 'CONTROL',  preset: 'CONTROL',  category: 'atmosphere', def: 0,   hl: 0 },
  { key: 'co2',          label: 'CO2 Jet',                    ma2Id: 'CO2',                feature: 'CONTROL',  preset: 'CONTROL',  category: 'atmosphere', def: 0,   hl: 0 },
  { key: 'spark',        label: 'Cold Spark / Pyro',          ma2Id: 'SPARK',              feature: 'CONTROL',  preset: 'CONTROL',  category: 'atmosphere', def: 0,   hl: 0 },
  { key: 'bubble',       label: 'Bubble',                     ma2Id: 'BUBBLE',             feature: 'CONTROL',  preset: 'CONTROL',  category: 'atmosphere', def: 0,   hl: 0 },
  { key: 'snow',         label: 'Snow',                       ma2Id: 'SNOW',               feature: 'CONTROL',  preset: 'CONTROL',  category: 'atmosphere', def: 0,   hl: 0 },

  // 10. Other / Custom
  { key: 'raw',          label: 'Raw DMX',                    ma2Id: 'RAW',                feature: 'CONTROL',  preset: 'CONTROL',  category: 'other',      def: 0,   hl: 0 },
  { key: 'reserved',     label: 'Reserved',                   ma2Id: 'RESERVED',           feature: 'CONTROL',  preset: 'CONTROL',  category: 'other',      def: 0,   hl: 0 },
];

const BY_KEY = new Map(ATTRIBUTE_LIBRARY.map((a) => [a.key.toLowerCase(), a]));
const BY_MA2_ID = new Map(ATTRIBUTE_LIBRARY.map((a) => [a.ma2Id.toLowerCase(), a]));
const BY_LABEL = new Map(ATTRIBUTE_LIBRARY.map((a) => [a.label.toLowerCase(), a]));

const COMMON_ALIASES = {
  dim: 'dimmer',
  intensity: 'dimmer',
  master_dimmer: 'dimmer',
  masterdimmer: 'dimmer',
  dimmer_fine: 'dim_fine',
  dimfine: 'dim_fine',
  intensity_fine: 'dim_fine',
  dimmer_16bit: 'dim_fine',
  dim_16bit: 'dim_fine',
  dimmer_speed: 'dim_speed',
  dimspeed: 'dim_speed',
  dimmer_curve: 'dim_curve',
  curve: 'dim_curve',

  pan_coarse: 'pan',
  x: 'pan',
  pan_low: 'pan_fine',
  panfine: 'pan_fine',
  pan_16bit: 'pan_fine',
  x_fine: 'pan_fine',
  tilt_coarse: 'tilt',
  y: 'tilt',
  tilt_low: 'tilt_fine',
  tiltfine: 'tilt_fine',
  tilt_16bit: 'tilt_fine',
  y_fine: 'tilt_fine',
  pt_speed: 'pos_speed',
  pan_tilt_speed: 'pos_speed',
  pantiltspeed: 'pos_speed',
  position_speed: 'pos_speed',
  xy_speed: 'pos_speed',
  vector_speed: 'pos_speed',

  red: 'color_r',
  r: 'color_r',
  green: 'color_g',
  g: 'color_g',
  blue: 'color_b',
  b: 'color_b',
  white: 'color_w',
  w: 'color_w',
  amber: 'color_a',
  a: 'color_a',
  uv: 'color_uv',
  lime: 'color_lime',
  cyan: 'color_c',
  c: 'color_c',
  magenta: 'color_m',
  m: 'color_m',
  yellow: 'color_y',
  y_color: 'color_y',
  color: 'color_wheel1',
  color1: 'color_wheel1',
  color_wheel: 'color_wheel1',
  color2: 'color_wheel2',
  color_temp: 'cto',
  colormacros: 'color_macro',
  color_macros: 'color_macro',
  color_mix_mode: 'colormixmode',

  prism: 'prism1',
  prisma: 'prism1',
  prisma1: 'prism1',
  prism_rot: 'prism1_pos',
  prism_rotate: 'prism1_pos',
  prism1_rot: 'prism1_pos',
  prisma1_pos: 'prism1_pos',
  prisma2: 'prism2',
  prism2_rot: 'prism2_pos',
  prisma2_pos: 'prism2_pos',
  prisma3: 'prism3',
  prism3_rot: 'prism3_pos',
  prisma3_pos: 'prism3_pos',
  prisma4: 'prism4',
  prism4_rot: 'prism4_pos',
  prisma4_pos: 'prism4_pos',
  prism_macro: 'prism_comb',
  prismacomb: 'prism_comb',

  gobo: 'gobo1',
  gobo_wheel: 'gobo1',
  gobo_wheel_1: 'gobo1',
  gobo_rot: 'gobo1_pos',
  gobo_rotate: 'gobo1_pos',
  gobo1_rot: 'gobo1_pos',
  gobo2_rot: 'gobo2_pos',
  gobo3_rot: 'gobo3_pos',
  animation: 'anim_wheel',
  animation_wheel: 'anim_wheel',
  animation_rot: 'anim_pos',
  animationwheel: 'anim_wheel',
  animationwheel_pos: 'anim_pos',

  shutter_strobe: 'strobe',
  strobe_shutter: 'strobe',
  frost: 'frost1',
  beam_shaper: 'beamshaper',
  shaper_rotate: 'shaper_rot',
  shaperrot: 'shaper_rot',

  lamp: 'lamp_control',
  lampcontrol: 'lamp_control',
  fixture_reset: 'reset',
  fixtureglobalreset: 'reset',
  pan_tilt_reset: 'pt_reset',
  pantiltreset: 'pt_reset',
  auto: 'macro',
  auto_program: 'macro',
  effect: 'macro',
  function: 'control',
  none: 'dummy',
  unused: 'dummy',
  empty: 'dummy',
  blank: 'dummy',
  nc: 'dummy',

  blower: 'fan',
  fan_speed: 'fan',
  smoke: 'fog',
  fogger: 'fog',
  pyro: 'spark',
  cold_spark: 'spark',
  raw_dmx: 'raw',
};

export const DUMMY_ATTR = BY_KEY.get('dummy');

export function findExactAttr(key) {
  if (!key) return null;
  return BY_KEY.get(String(key).trim().toLowerCase()) || null;
}

function normalizeToken(input) {
  return String(input || '')
    .trim()
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '_')
    .replace(/^_+|_+$/g, '');
}

export function resolveAttr(rawAttrKey, manualLabel = '') {
  const candidate = String(rawAttrKey || '').trim().toLowerCase();

  if (BY_KEY.has(candidate)) return { attr: BY_KEY.get(candidate), exact: true };
  if (BY_MA2_ID.has(candidate)) return { attr: BY_MA2_ID.get(candidate), exact: false };
  if (BY_LABEL.has(candidate)) return { attr: BY_LABEL.get(candidate), exact: false };

  const norm = normalizeToken(candidate);
  if (BY_KEY.has(norm)) return { attr: BY_KEY.get(norm), exact: false };
  if (COMMON_ALIASES[norm] && BY_KEY.has(COMMON_ALIASES[norm])) {
    return { attr: BY_KEY.get(COMMON_ALIASES[norm]), exact: false };
  }

  const labelNorm = normalizeToken(manualLabel);
  if (labelNorm) {
    if (BY_KEY.has(labelNorm)) return { attr: BY_KEY.get(labelNorm), exact: false };
    if (COMMON_ALIASES[labelNorm] && BY_KEY.has(COMMON_ALIASES[labelNorm])) {
      return { attr: BY_KEY.get(COMMON_ALIASES[labelNorm]), exact: false };
    }
  }

  return { attr: DUMMY_ATTR, exact: false };
}

export function buildPromptCatalog() {
  return ATTRIBUTE_LIBRARY.map(
    (item) => `- key: "${item.key}" | label: "${item.label}" | ma2Id: "${item.ma2Id}" | cat: ${item.category} | def: ${item.def} | hl: ${item.hl}`
  ).join('\n');
}
