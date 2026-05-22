import React from "react";
import { Link, useLocation } from "react-router-dom";
import Navbar from "../../components/user/Home/NavBar";
import RoomLookupFooterSection from "../../components/user/LookupTheRoom/RoomLookupFooterSection";
import { APP_ROUTES } from "../../../../utils/appRoutes";
import "./NotFoundPage.css";

const NotFoundPage = () => {
  const location = useLocation();
  const query = new URLSearchParams(location.search);
  const reason = query.get("reason") || "Liên kết hoặc hành động bạn mở hiện chưa có dữ liệu tương ứng trong giao diện này.";
  const action = query.get("action") || location.pathname;

  return (
    <>
      <Navbar />
      <main className="not-found-page">
        <div className="not-found-page__container">
          <section className="not-found-page__hero">
            <div className="not-found-page__badge">404 • Không tìm thấy</div>
            <h1>Trang hoặc hành động này hiện chưa khả dụng</h1>
            <p>
              {reason}
            </p>
            <div className="not-found-page__meta">
              <span>Đích yêu cầu</span>
              <strong>{action}</strong>
            </div>
            <div className="not-found-page__actions">
              <Link className="not-found-page__action not-found-page__action--primary" to={APP_ROUTES.home}>Về trang chủ</Link>
              <Link className="not-found-page__action not-found-page__action--secondary" to={APP_ROUTES.support}>Đi tới hỗ trợ</Link>
            </div>
          </section>

          <section className="not-found-page__grid">
            <article className="not-found-page__card">
              <h2>Bạn có thể làm gì tiếp theo?</h2>
              <ul>
                <li>Thử lại bằng trang FAQ và tìm kiếm theo từ khóa gần nhất.</li>
                <li>Mở trang hỗ trợ để gửi ticket nếu đây là chức năng bạn cần dùng thật.</li>
                <li>Kiểm tra lại đường dẫn hoặc quay về trang trước đó.</li>
              </ul>
            </article>

            <article className="not-found-page__card">
              <h2>Gợi ý nhanh</h2>
              <div className="not-found-page__links">
                <Link to={APP_ROUTES.faq}>FAQ &amp; Thủ tục</Link>
                <Link to={APP_ROUTES.roomLookup}>Tra cứu phòng</Link>
                <Link to={APP_ROUTES.map}>Bản đồ / Tìm đường</Link>
                <Link to={APP_ROUTES.contact}>Liên hệ hệ thống</Link>
              </div>
            </article>
          </section>
        </div>
      </main>
      <RoomLookupFooterSection />
    </>
  );
};

export default NotFoundPage;
