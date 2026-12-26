import {
  Building2,
  CalendarCheck2,
  Flag,
  LayoutDashboard,
  type LucideIcon,
  Shield,
  Star,
  Swords,
  Trophy,
  UserCheck,
  Users,
} from "lucide-react";

export interface NavSubItem {
  title: string;
  url: string;
  icon?: LucideIcon;
  comingSoon?: boolean;
  newTab?: boolean;
  isNew?: boolean;
}

export interface NavMainItem {
  title: string;
  url: string;
  icon?: LucideIcon;
  subItems?: NavSubItem[];
  comingSoon?: boolean;
  newTab?: boolean;
  isNew?: boolean;
}

export interface NavGroup {
  id: number;
  label?: string;
  items: NavMainItem[];
}

export const sidebarItems: NavGroup[] = [
  {
    id: 1,
    label: "Hệ thống",
    items: [
      {
        title: "Tổng quan",
        url: "/dashboard/default",
        icon: LayoutDashboard,
      },
    ],
  },
  {
    id: 2,
    label: "Quản lý",
    items: [
      {
        title: "Người dùng",
        url: "/dashboard/users",
        icon: Users,
      },
      {
        title: "Yêu cầu Owner",
        url: "/dashboard/owner-requests",
        icon: UserCheck,
      },
      {
        title: "Cơ sở sân",
        url: "/dashboard/venues",
        icon: Building2,
      },
      {
        title: "Môn thể thao",
        url: "/dashboard/sport-categories",
        icon: Trophy,
      },
      {
        title: "Đơn đặt sân",
        url: "/dashboard/bookings",
        icon: CalendarCheck2,
      },
      {
        title: "Kèo đấu",
        url: "/dashboard/matches",
        icon: Swords,
      },
      {
        title: "Đội nhóm",
        url: "/dashboard/teams",
        icon: Shield,
      },
      {
        title: "Đánh giá",
        url: "/dashboard/reviews",
        icon: Star,
      },
      {
        title: "Khiếu nại & Vi phạm",
        url: "/dashboard/reports",
        icon: Flag,
      },
    ],
  },
];
