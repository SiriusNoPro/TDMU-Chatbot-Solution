import React from "react";
import { NavLink, useNavigate } from "react-router-dom";
import { identityApi } from "../../../../../services/api";
import { notifyInfo } from "../../../../../utils/feedback";
import "./AdminSidebar.css";

const menuItems = [
  { id: "dashboard", path: "/admin/dashboard", label: "Dashboard", hint: "Tổng quan hệ thống", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><rect x="3" y="3" width="7" height="9" rx="1" /><rect x="14" y="3" width="7" height="5" rx="1" /><rect x="14" y="12" width="7" height="9" rx="1" /><rect x="3" y="16" width="7" height="5" rx="1" /></svg>) },
  { id: "content", path: "/admin/content-management", label: "Content", hint: "Trang và nội dung", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" /><polyline points="14 2 14 8 20 8" /><line x1="16" y1="13" x2="8" y2="13" /><line x1="16" y1="17" x2="8" y2="17" /><polyline points="10 9 9 9 8 9" /></svg>) },
  { id: "faq", path: "/admin/faq-procedure-management", label: "FAQ & Thủ tục", hint: "Kho tri thức nhanh", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><circle cx="12" cy="12" r="10" /><path d="M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3" /><line x1="12" y1="17" x2="12.01" y2="17" /></svg>) },
  { id: "maps", path: "/admin/maps-and-pathways-management", label: "Maps & Pathways", hint: "Node, edge, dataset", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><polygon points="3 6 9 3 15 6 21 3 21 18 15 21 9 18 3 21" /><line x1="9" y1="3" x2="9" y2="18" /><line x1="15" y1="6" x2="15" y2="21" /></svg>) },
  { id: "poi", path: "/admin/poi-and-rooms-management", label: "POI & Rooms", hint: "Phòng và điểm đến", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z" /><circle cx="12" cy="10" r="3" /></svg>) },
  { id: "schedules", path: "/admin/class-schedules", label: "Schedules", hint: "Lịch học và lớp", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><rect x="3" y="4" width="18" height="18" rx="2" ry="2" /><line x1="16" y1="2" x2="16" y2="6" /><line x1="8" y1="2" x2="8" y2="6" /><line x1="3" y1="10" x2="21" y2="10" /></svg>) },
  { id: "tickets", path: "/admin/tickets", label: "Tickets", hint: "Yêu cầu hỗ trợ", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M4 15s1-1 4-1 5 2 8 2 4-1 4-1V3s-1 1-4 1-5-2-8-2-4 1-4 1z" /><line x1="4" y1="22" x2="4" y2="15" /></svg>) },
  { id: "permissions", path: "/admin/permissions", label: "Permissions", hint: "Tài khoản và vai trò", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" /></svg>) },
  { id: "feedback", path: "/admin/feedback", label: "Feedback", hint: "Phản hồi người dùng", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M21 11.5a8.38 8.38 0 0 1-.9 3.8 8.5 8.5 0 0 1-7.6 4.7 8.38 8.38 0 0 1-3.8-.9L3 21l1.9-5.7a8.38 8.38 0 0 1-.9-3.8 8.5 8.5 0 0 1 4.7-7.6 8.38 8.38 0 0 1 3.8-.9h.5a8.48 8.48 0 0 1 8 8v.5z" /></svg>) },
  { id: "reports", path: "/admin/reports", label: "Reports", hint: "Báo cáo và chỉ số", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><line x1="18" y1="20" x2="18" y2="10" /><line x1="12" y1="20" x2="12" y2="4" /><line x1="6" y1="20" x2="6" y2="14" /></svg>) },
  { id: "settings", path: "/admin/setting", label: "Settings", hint: "Thiết lập hệ thống", icon: (<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><circle cx="12" cy="12" r="3" /><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 0 1 0 2.83 2 2 0 0 1-2.83 0l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-2 2 2 2 0 0 1-2-2v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 0 1-2.83 0 2 2 0 0 1 0-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1-2-2 2 2 0 0 1-2-2h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 0 1 0-2.83 2 2 0 0 1 2.83 0l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 2-2 2 2 0 0 1 2 2v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 0 1 2.83 0 2 2 0 0 1 0 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 0 1 2 2 2 2 0 0 1-2 2h-.09a1.65 1.65 0 0 0-1.51 1z" /></svg>) },
];

const AdminSidebar = () => {
  const navigate = useNavigate();

  const handleLogout = async () => {
    try {
      await identityApi.logout({ reason: "ADMIN_SIDEBAR_LOGOUT" });
    } catch {
      // Luon don session local.
    } finally {
      localStorage.removeItem("tdmu_auth");
      notifyInfo("Đã đăng xuất quản trị.", "Đăng xuất");
      navigate("/admin/", { replace: true });
    }
  };

  return (
    <aside className="admin-sidebar">
      <div className="admin-sidebar__brand">
        <div className="admin-sidebar__brand-mark">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M12 3l8 4-8 4-8-4 8-4z" /><path d="M4 13l8 4 8-4" /><path d="M4 17l8 4 8-4" /></svg>
        </div>
        <div className="admin-sidebar__brand-copy">
          <div className="admin-sidebar__brand-title">TDMU AI Admin</div>
          <div className="admin-sidebar__brand-subtitle">Control Center</div>
        </div>
      </div>

      <div className="admin-sidebar__section-label">Quản trị</div>
      <nav className="admin-sidebar__nav">
        {menuItems.map((item) => (
          <NavLink key={item.id} to={item.path} className={({ isActive }) => `admin-sidebar__item admin-sidebar__link ${isActive ? "active" : ""}`}>
            <span className="admin-sidebar__icon">{item.icon}</span>
            <span className="admin-sidebar__label-wrap">
              <span className="admin-sidebar__label">{item.label}</span>
              <span className="admin-sidebar__hint">{item.hint}</span>
            </span>
          </NavLink>
        ))}
      </nav>

      <div className="admin-sidebar__footer">
        <button onClick={handleLogout} className="admin-sidebar__item admin-sidebar__logout" type="button">
          <span className="admin-sidebar__icon">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4" /><polyline points="16 17 21 12 16 7" /><line x1="21" y1="12" x2="9" y2="12" /></svg>
          </span>
          <span className="admin-sidebar__label-wrap">
            <span className="admin-sidebar__label">Đăng xuất</span>
            <span className="admin-sidebar__hint">Thoát phiên quản trị</span>
          </span>
        </button>
      </div>
    </aside>
  );
};

export default AdminSidebar;
