export const SKILL_LEVELS = [
  'NEWBIE',
  'YẾU',
  'TB YẾU',
  'TB',
  'TB+',
  'TB Khá',
  'Khá',
] as const;

export type SkillLevel = (typeof SKILL_LEVELS)[number];

export function toBackendGender(label: string): string | null {
  const normalized = label.trim().toUpperCase();
  if (normalized === 'NAM' || normalized === 'MALE') return 'MALE';
  if (normalized === 'NỮ' || normalized === 'NU' || normalized === 'FEMALE') return 'FEMALE';
  if (normalized === 'KHÁC' || normalized === 'KHAC' || normalized === 'OTHER') return 'OTHER';
  return null;
}

export function toDisplayGender(code?: string | null): string {
  if (!code) return 'Chọn giới tính';
  const normalized = code.trim().toUpperCase();
  if (normalized === 'MALE' || normalized === 'NAM') return 'Nam';
  if (normalized === 'FEMALE' || normalized === 'NỮ' || normalized === 'NU') return 'Nữ';
  if (normalized === 'OTHER' || normalized === 'KHÁC' || normalized === 'KHAC') return 'Khác';
  return code;
}
