import AdminSidebar from "../../components/admin/DashBoard/AdminSidebar";
import AdminTicketsConnected from "../../components/admin/Tickets/AdminTicketsConnected";
import AdminMiniChatWidget from "../../components/MiniChat/AdminMiniChatWidget";
import "./AdminLayout.css";

function Tickets() {
  return (
    <div className="admin-layout-wrapper">
      <AdminSidebar />
      <main className="admin-main">
        <AdminTicketsConnected />
      </main>
      <AdminMiniChatWidget />
    </div>
  );
}

export default Tickets;
