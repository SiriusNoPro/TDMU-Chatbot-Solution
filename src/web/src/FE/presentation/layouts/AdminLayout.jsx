import AdminSidebar from "../components/admin/DashBoard/AdminSidebar";
import "../pages/Admin/AdminLayout.css";

function AdminLayout({ children }) {
  return (
    <div className="admin-layout-wrapper">
      <AdminSidebar />
      <main className="admin-main">{children}</main>
    </div>
  );
}

export default AdminLayout;
