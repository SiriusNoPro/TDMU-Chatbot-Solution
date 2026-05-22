import React, { Suspense, lazy, useEffect } from "react";
import { Route, Routes } from "react-router-dom";
import HomePage from "./FE/presentation/pages/Home/HomePage";
import Login from "./FE/presentation/components/user/Login/Login";
import AppFeedbackLayer from "./FE/presentation/components/common/AppFeedbackLayer";
import RequireTdmuAccess from "./components/RequireTdmuAccess";
import StaticInformationPage from "./FE/presentation/pages/Common/StaticInformationPage";
import NotFoundPage from "./FE/presentation/pages/Common/NotFoundPage";

const AboutPage = lazy(() => import("./FE/presentation/pages/Home/AboutPage"));
const FaqProcedure = lazy(() => import("./FE/presentation/pages/Home/FaqProcedure"));
const MapDirection = lazy(() => import("./FE/presentation/pages/Home/MapDirection"));
const LookupTheRoom = lazy(() => import("./FE/presentation/pages/Home/LookupTheRoom"));
const SupportPage = lazy(() => import("./FE/presentation/pages/Home/SupportPage"));
const Register = lazy(() => import("./FE/presentation/pages/Home/RegisterPage"));
const ForgotPassword = lazy(() => import("./FE/presentation/pages/Home/ForgotPassword"));

const ADMIN_APP_ORIGIN = "http://localhost:5174";

const AdminPortalRedirect = ({ path = "" }) => {
  useEffect(() => {
    const normalizedPath = String(path || "").startsWith("/") ? path : `/${path}`;
    window.location.replace(`${ADMIN_APP_ORIGIN}${normalizedPath}`);
  }, [path]);

  return null;
};

const privacySections = [
  {
    heading: "Phạm vi dữ liệu",
    paragraphs: [
      "Hệ thống TDMU AI chỉ thu thập những thông tin cần thiết để xử lý đăng nhập, tra cứu học vụ, hỗ trợ bản đồ và tiếp nhận yêu cầu hỗ trợ.",
      "Các biểu mẫu trên giao diện sẽ hiển thị rõ mục đích sử dụng để người dùng chủ động quyết định trước khi gửi dữ liệu.",
    ],
  },
  {
    heading: "Cách sử dụng dữ liệu",
    paragraphs: [
      "Dữ liệu được dùng để xác thực tài khoản, cá nhân hóa trải nghiệm và chuyển đúng yêu cầu đến đúng đơn vị xử lý trong trường.",
      "Thông tin không phục vụ mục đích thương mại bên ngoài hệ thống và phải tuân theo quy trình quản trị dữ liệu nội bộ của trường.",
    ],
  },
  {
    heading: "Quyền của người dùng",
    paragraphs: [
      "Người dùng có thể liên hệ cổng hỗ trợ để yêu cầu cập nhật, hiệu chỉnh hoặc xóa thông tin không còn phù hợp trong phạm vi cho phép.",
    ],
  },
];

const termsSections = [
  {
    heading: "Điều kiện sử dụng",
    paragraphs: [
      "Người dùng cần sử dụng hệ thống đúng mục đích học tập, tra cứu, hỗ trợ hành chính và phản hồi dịch vụ trong phạm vi hoạt động của Đại học Thủ Dầu Một.",
      "Không được sử dụng nền tảng để phát tán nội dung sai sự thật, quấy rối hoặc gây ảnh hưởng đến vận hành chung của hệ thống.",
    ],
  },
  {
    heading: "Giới hạn trách nhiệm",
    paragraphs: [
      "Kết quả AI mang tính chất hỗ trợ tham khảo. Với các thủ tục hoặc quyết định quan trọng, người dùng vẫn cần đối chiếu với thông báo chính thức từ nhà trường.",
    ],
  },
  {
    heading: "Cập nhật điều khoản",
    paragraphs: [
      "Nhà trường có thể điều chỉnh nội dung để phù hợp với quy định vận hành thực tế và sẽ cập nhật trên giao diện khi cần thiết.",
    ],
  },
];

const contactSections = [
  {
    heading: "Kênh hỗ trợ chính",
    paragraphs: [
      "Bạn có thể gửi ticket trực tiếp trong cổng hỗ trợ để hệ thống phân loại và chuyển đến đúng đơn vị phụ trách.",
      "Email hỗ trợ mặc định trên giao diện là hotro@tdmu.edu.vn để người dùng dễ liên hệ khi cần trao đổi bổ sung.",
    ],
  },
  {
    heading: "Khi nào nên liên hệ",
    paragraphs: [
      "Hãy liên hệ khi cần hỗ trợ đăng nhập, tra cứu phòng học, phản hồi dữ liệu bản đồ, hỏi về quy trình học vụ hoặc báo lỗi giao diện.",
    ],
  },
];

const admissionsSections = [
  {
    heading: "Thông tin dành cho tân sinh viên",
    paragraphs: [
      "Trang này tổng hợp nhanh lộ trình nhập học, các giấy tờ cần chuẩn bị, học phí, lệ phí và những mốc thời gian quan trọng đầu khóa.",
      "Để tra cứu chi tiết hơn, bạn có thể mở mục FAQ & Thủ tục hoặc gửi ticket hỗ trợ để được hướng dẫn theo từng trường hợp cụ thể.",
    ],
  },
  {
    heading: "Chuẩn bị trước khi đến trường",
    paragraphs: [
      "Nên kiểm tra trước danh mục hồ sơ, phòng ban tiếp nhận và vị trí các tòa nhà liên quan để tránh mất thời gian trong ngày làm thủ tục.",
    ],
  },
];

export default function App() {
  return (
    <>
      <AppFeedbackLayer />
      <Suspense fallback={null}>
        <Routes>
        <Route path="/" element={<HomePage />} />
        <Route path="/gioi-thieu" element={<AboutPage />} />
        <Route path="/faq-thu-tuc" element={<FaqProcedure />} />
        <Route
          path="/ban-do-tim-duong"
          element={(
            <RequireTdmuAccess>
              <MapDirection />
            </RequireTdmuAccess>
          )}
        />
        <Route
          path="/tra-cuu-phong-hoc"
          element={(
            <RequireTdmuAccess>
              <LookupTheRoom />
            </RequireTdmuAccess>
          )}
        />
        <Route
          path="/ho-tro"
          element={(
            <RequireTdmuAccess>
              <SupportPage />
            </RequireTdmuAccess>
          )}
        />

        <Route path="/admin-dashboard" element={<AdminPortalRedirect path="/admin/dashboard" />} />
        <Route path="/admin/content-management" element={<AdminPortalRedirect path="/admin/content-management" />} />
        <Route path="/admin/faq-procedure-management" element={<AdminPortalRedirect path="/admin/faq-procedure-management" />} />
        <Route path="/admin/maps-and-pathways-management" element={<AdminPortalRedirect path="/admin/maps-and-pathways-management" />} />
        <Route path="/admin/poi-and-rooms-management" element={<AdminPortalRedirect path="/admin/poi-and-rooms-management" />} />
        <Route path="/admin/class-schedules" element={<AdminPortalRedirect path="/admin/class-schedules" />} />
        <Route path="/admin/tickets" element={<AdminPortalRedirect path="/admin/tickets" />} />
        <Route path="/admin/permissions" element={<AdminPortalRedirect path="/admin/permissions" />} />
        <Route path="/admin/feedback" element={<AdminPortalRedirect path="/admin/feedback" />} />
        <Route path="/admin/setting" element={<AdminPortalRedirect path="/admin/setting" />} />
        <Route path="/admin/reports" element={<AdminPortalRedirect path="/admin/reports" />} />

        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
        <Route path="/forgot-password" element={<ForgotPassword />} />
        <Route
          path="/chinh-sach-bao-mat"
          element={(
            <StaticInformationPage
              eyebrow="Thông tin pháp lý"
              title="Chính sách bảo mật"
              description="Trang này cung cấp điểm tóm tắt về cách hệ thống TDMU AI tiếp nhận, sử dụng và bảo vệ dữ liệu người dùng trong quá trình vận hành."
              sections={privacySections}
            />
          )}
        />
        <Route
          path="/dieu-khoan-su-dung"
          element={(
            <StaticInformationPage
              eyebrow="Thông tin pháp lý"
              title="Điều khoản sử dụng"
              description="Các nguyên tắc dưới đây giúp người dùng hiểu rõ phạm vi sử dụng phù hợp của nền tảng TDMU AI trong bối cảnh học tập và hỗ trợ hành chính."
              sections={termsSections}
            />
          )}
        />
        <Route
          path="/lien-he"
          element={(
            <StaticInformationPage
              eyebrow="Liên hệ & hỗ trợ"
              title="Liên hệ hệ thống"
              description="Bạn có thể sử dụng cổng hỗ trợ hoặc email liên hệ để gửi yêu cầu liên quan đến học vụ, tài khoản, dữ liệu bản đồ và phản hồi trải nghiệm."
              sections={contactSections}
            />
          )}
        />
        <Route
          path="/tuyen-sinh"
          element={(
            <StaticInformationPage
              eyebrow="Tân sinh viên"
              title="Thông tin tuyển sinh và nhập học"
              description="Trang điều hướng nhanh dành cho người học mới, giúp bạn tìm đến đúng khu vực FAQ, hồ sơ nhập học và hỗ trợ khi cần."
              sections={admissionsSections}
            />
          )}
        />
        <Route path="/khong-tim-thay" element={<NotFoundPage />} />
        <Route path="*" element={<NotFoundPage />} />
        </Routes>
      </Suspense>
    </>
  );
}
