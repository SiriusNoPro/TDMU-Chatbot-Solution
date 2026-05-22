import AdminSidebar from "../../components/admin/DashBoard/AdminSidebar";
import Screen from "../../components/admin/MapsAndPathways/AdminMapsAndPathwaysConnectedFixed";
import AdminMiniChatWidget from "../../components/MiniChat/AdminMiniChatWidget";
import "./AdminLayout.css";

function MapsAndPathways() {
  return (
    <div className="admin-layout-wrapper">
      <AdminSidebar />
      <main className="admin-main">
        <Screen />
      </main>
      <AdminMiniChatWidget />
    </div>
  );
}

export default MapsAndPathways;
