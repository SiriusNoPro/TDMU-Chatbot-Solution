import AdminSidebar from "../../components/admin/DashBoard/AdminSidebar";
import AdminFeedbackConnected from "../../components/admin/Feedback/AdminFeedbackConnected";
import AdminMiniChatWidget from "../../components/MiniChat/AdminMiniChatWidget";
import "./AdminLayout.css";

function Feedback() {
  return (
    <div className="admin-layout-wrapper">
      <AdminSidebar />
      <main className="admin-main">
        <AdminFeedbackConnected />
      </main>
      <AdminMiniChatWidget />
    </div>
  );
}

export default Feedback;
