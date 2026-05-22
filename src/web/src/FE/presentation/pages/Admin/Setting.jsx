import AdminSidebar from "../../components/admin/DashBoard/AdminSidebar";
import AdminSetting from "../../components/admin/Setting/AdminSetting";
import AdminMiniChatWidget from "../../components/MiniChat/AdminMiniChatWidget";
import "./AdminLayout.css";

function Setting() {
  return (
    <div className="admin-layout-wrapper">
      <AdminSidebar />
      <main className="admin-main">
        <AdminSetting />
      </main>
      <AdminMiniChatWidget />
    </div>
  );
}

export default Setting;
