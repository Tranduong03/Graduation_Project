export interface GroupableCourt {
  courtId: string;
  courtName: string;
  sportType?: string;
}

export interface SportCategoryOption {
  name: string;
}

export interface CourtGroup<T extends GroupableCourt> {
  groupName: string;
  courts: T[];
}

export function compareCourtNames(a: string, b: string): number {
  return a.localeCompare(b, 'vi', { numeric: true, sensitivity: 'base' });
}

export function getGroupForCourt(
  court: GroupableCourt,
  sportsCategories: SportCategoryOption[] = []
): string {
  if (court.sportType) {
    return court.sportType;
  }

  const nameLower = court.courtName.toLowerCase().trim();

  if (sportsCategories.length > 0) {
    const match = sportsCategories.find((cat) => {
      const catNameLower = cat.name.toLowerCase().trim();
      return (
        nameLower.includes(catNameLower) ||
        catNameLower.includes(nameLower) ||
        (catNameLower === 'quần vợt' && nameLower.includes('tennis'))
      );
    });
    if (match) return match.name;
  }

  if (
    nameLower.includes('cầu lông') ||
    nameLower.includes('badminton') ||
    nameLower.includes('cl')
  ) {
    return 'Cầu lông';
  }
  if (nameLower.includes('pickleball') || nameLower.includes('pb')) {
    return 'Pickleball';
  }
  if (
    nameLower.includes('bóng rổ') ||
    nameLower.includes('basketball') ||
    nameLower.includes('br') ||
    nameLower.includes('bb')
  ) {
    return 'Bóng rổ';
  }
  if (
    nameLower.includes('bóng đá') ||
    nameLower.includes('football') ||
    nameLower.includes('soccer') ||
    nameLower.includes('sân 5') ||
    nameLower.includes('sân 7')
  ) {
    return 'Bóng đá';
  }
  if (nameLower.includes('tennis') || nameLower.includes('quần vợt')) {
    return 'Quần vợt';
  }

  return 'Khác';
}

export function groupAndSortCourts<T extends GroupableCourt>(
  courts: T[],
  sportsCategories: SportCategoryOption[] = []
): CourtGroup<T>[] {
  const grouped = new Map<string, T[]>();

  courts.forEach((court) => {
    const groupName = getGroupForCourt(court, sportsCategories);
    const list = grouped.get(groupName);
    if (list) {
      list.push(court);
    } else {
      grouped.set(groupName, [court]);
    }
  });

  return Array.from(grouped.entries())
    .sort(([nameA], [nameB]) => {
      if (nameA === 'Khác' && nameB !== 'Khác') return 1;
      if (nameB === 'Khác' && nameA !== 'Khác') return -1;
      return compareCourtNames(nameA, nameB);
    })
    .map(([groupName, courtsInGroup]) => ({
      groupName,
      courts: [...courtsInGroup].sort((a, b) =>
        compareCourtNames(a.courtName, b.courtName)
      ),
    }));
}
