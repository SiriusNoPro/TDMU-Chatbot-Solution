import AdminSidebar from "../../components/admin/DashBoard/AdminSidebar";
import AdminClassSchedulesConnected from "../../components/admin/ClassSchedules/AdminClassSchedulesConnected";
import AdminMiniChatWidget from "../../components/MiniChat/AdminMiniChatWidget";
import "./AdminLayout.css";

function ClassSchedules() {
  return (
    <div className="admin-layout-wrapper">
      <AdminSidebar />
      <main className="admin-main">
        <AdminClassSchedulesConnected />
      </main>
      <AdminMiniChatWidget />
    </div>
  );
}

export default ClassSchedules;
