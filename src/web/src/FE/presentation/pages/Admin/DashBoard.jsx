import AdminSidebar from "../../components/admin/DashBoard/AdminSidebar";
import AdminMainContent from "../../components/admin/DashBoard/AdminMainContent";
import AdminMiniChatWidget from "../../components/MiniChat/AdminMiniChatWidget";
import "./AdminLayout.css";

function DashBoard() {
  return (
    <div className="admin-layout-wrapper">
      <AdminSidebar />
      <main className="admin-main">
        <AdminMainContent />
      </main>
      <AdminMiniChatWidget />
    </div>
  );
}

export default DashBoard;
