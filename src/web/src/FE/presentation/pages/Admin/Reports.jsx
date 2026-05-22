import AdminSidebar from "../../components/admin/DashBoard/AdminSidebar";
import AdminReports from "../../components/admin/Report/AdminReports";
import AdminMiniChatWidget from "../../components/MiniChat/AdminMiniChatWidget";
import "./AdminLayout.css";

function Reports() {
  return (
    <div className="admin-layout-wrapper">
      <AdminSidebar />
      <main className="admin-main">
        <AdminReports />
      </main>
      <AdminMiniChatWidget />
    </div>
  );
}

export default Reports;
