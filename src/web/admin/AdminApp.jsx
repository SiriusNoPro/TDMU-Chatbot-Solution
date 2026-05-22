import { Navigate, Route, Routes } from "react-router-dom";
import AppFeedbackLayer from "../src/FE/presentation/components/common/AppFeedbackLayer";
import DashBoard from "../src/FE/presentation/pages/Admin/DashBoard";
import ContentManagement from "../src/FE/presentation/pages/Admin/ContentManegement";
import AdminFaqProcedure from "../src/FE/presentation/pages/Admin/FaqProcedure";
import MapsAndPathways from "../src/FE/presentation/pages/Admin/MapsAndPathways";
import PoiAndRooms from "../src/FE/presentation/pages/Admin/PoiAndRooms";
import ClassSchedules from "../src/FE/presentation/pages/Admin/ClassSchedules";
import AdminTickets from "../src/FE/presentation/pages/Admin/Tickets";
import Permissions from "../src/FE/presentation/pages/Admin/Permissions";
import Feedback from "../src/FE/presentation/pages/Admin/Feedback";
import Setting from "../src/FE/presentation/pages/Admin/Setting";
import Reports from "../src/FE/presentation/pages/Admin/Reports";
import NotFoundPage from "../src/FE/presentation/pages/Common/NotFoundPage";
import RequireAdminAccess from "../src/components/RequireAdminAccess";
import AdminLogin from "./AdminLogin";

const AdminApp = () => (
  <>
    <AppFeedbackLayer />
    <Routes>
      <Route path="/" element={<Navigate to="/admin/" replace />} />
      <Route path="/admin" element={<Navigate to="/admin/" replace />} />
      <Route path="/admin/" element={<AdminLogin />} />
      <Route path="/login" element={<Navigate to="/admin/" replace />} />
      <Route path="/admin/login" element={<Navigate to="/admin/" replace />} />

      <Route path="/admin/dashboard" element={<RequireAdminAccess><DashBoard /></RequireAdminAccess>} />
      <Route path="/admin/content-management" element={<RequireAdminAccess><ContentManagement /></RequireAdminAccess>} />
      <Route path="/admin/faq-procedure-management" element={<RequireAdminAccess><AdminFaqProcedure /></RequireAdminAccess>} />
      <Route path="/admin/maps-and-pathways-management" element={<RequireAdminAccess><MapsAndPathways /></RequireAdminAccess>} />
      <Route path="/admin/poi-and-rooms-management" element={<RequireAdminAccess><PoiAndRooms /></RequireAdminAccess>} />
      <Route path="/admin/class-schedules" element={<RequireAdminAccess><ClassSchedules /></RequireAdminAccess>} />
      <Route path="/admin/tickets" element={<RequireAdminAccess><AdminTickets /></RequireAdminAccess>} />
      <Route path="/admin/permissions" element={<RequireAdminAccess><Permissions /></RequireAdminAccess>} />
      <Route path="/admin/feedback" element={<RequireAdminAccess><Feedback /></RequireAdminAccess>} />
      <Route path="/admin/setting" element={<RequireAdminAccess><Setting /></RequireAdminAccess>} />
      <Route path="/admin/reports" element={<RequireAdminAccess><Reports /></RequireAdminAccess>} />

      <Route path="/dashboard" element={<Navigate to="/admin/dashboard" replace />} />
      <Route path="/content-management" element={<Navigate to="/admin/content-management" replace />} />
      <Route path="/faq-procedure-management" element={<Navigate to="/admin/faq-procedure-management" replace />} />
      <Route path="/maps-and-pathways-management" element={<Navigate to="/admin/maps-and-pathways-management" replace />} />
      <Route path="/poi-and-rooms-management" element={<Navigate to="/admin/poi-and-rooms-management" replace />} />
      <Route path="/class-schedules" element={<Navigate to="/admin/class-schedules" replace />} />
      <Route path="/tickets" element={<Navigate to="/admin/tickets" replace />} />
      <Route path="/permissions" element={<Navigate to="/admin/permissions" replace />} />
      <Route path="/feedback" element={<Navigate to="/admin/feedback" replace />} />
      <Route path="/setting" element={<Navigate to="/admin/setting" replace />} />
      <Route path="/reports" element={<Navigate to="/admin/reports" replace />} />
      <Route path="/admin-dashboard" element={<Navigate to="/admin/dashboard" replace />} />

      <Route path="/khong-tim-thay" element={<NotFoundPage />} />
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  </>
);

export default AdminApp;
