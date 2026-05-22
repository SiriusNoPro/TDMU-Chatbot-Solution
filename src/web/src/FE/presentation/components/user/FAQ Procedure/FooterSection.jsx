import React from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import './FooterSection.css';

const supportData = [
  {
    id: 1,
    title: 'Gửi yêu cầu hỗ trợ',
    description: 'Gửi ticket hỗ trợ kỹ thuật hoặc giải quyết thắc mắc học vụ theo đúng đầu mối xử lý.',
    action: 'Truy cập cổng hỗ trợ',
    link: APP_ROUTES.support,
    icon: (
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <path d="M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z" />
        <polyline points="22,6 12,13 2,6" />
      </svg>
    ),
  },
  {
    id: 2,
    title: 'Liên hệ đơn vị',
    description: 'Xem trang liên hệ khi bạn cần kết nối trực tiếp với bộ phận hoặc đầu mối chuyên trách.',
    action: 'Xem danh bạ',
    link: APP_ROUTES.contact,
    icon: (
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <path d="M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-6-6 19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 4.11 2h3a2 2 0 0 1 2 1.72 12.84 12.84 0 0 0 .7 2.81 2 2 0 0 1-.45 2.11L8.09 9.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45 12.84 12.84 0 0 0 2.81.7A2 2 0 0 1 22 16.92z" />
      </svg>
    ),
  },
  {
    id: 3,
    title: 'Phản hồi hệ thống',
    description: 'Đóng góp ý kiến cải thiện giao diện, chất lượng dữ liệu và trải nghiệm sử dụng của người học.',
    action: 'Gửi phản hồi',
    link: APP_ROUTES.support,
    icon: (
      <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <path d="M21 11.5a8.38 8.38 0 0 1-.9 3.8 8.5 8.5 0 0 1-7.6 4.7 8.38 8.38 0 0 1-3.8-.9L3 21l1.9-5.7a8.38 8.38 0 0 1-.9-3.8 8.5 8.5 0 0 1 4.7-7.6 8.38 8.38 0 0 1 3.8-.9h.5a8.48 8.48 0 0 1 8 8v.5z" />
      </svg>
    ),
  },
];

const checklist = [
  'Xác định đúng loại vấn đề: tài khoản, học vụ, dữ liệu bản đồ hay giao diện.',
  'Chuẩn bị mã số sinh viên, tên phòng hoặc ảnh minh họa nếu cần đối chiếu.',
  'Chuyển sang ticket khi FAQ chưa đủ để giải quyết trường hợp cụ thể.',
];

export default function SupportPortal() {
  const navigate = useNavigate();

  return (
    <div className="support-portal">
      <div className="support-portal__intro">
        <div className="support-portal__intro-copy">
          <span className="support-portal__eyebrow">Bước tiếp theo khi chưa tìm thấy câu trả lời</span>
          <h2>Chọn đúng kênh hỗ trợ để xử lý nhanh hơn</h2>
          <p>
            Sau khi tra cứu FAQ hoặc danh mục tân sinh viên, bạn có thể chuyển tiếp sang các kênh bên dưới để gửi yêu cầu,
            liên hệ đúng đơn vị hoặc phản hồi giúp hệ thống vận hành tốt hơn.
          </p>
        </div>

        <div className="support-portal__intro-metrics">
          <div>
            <strong>1 nơi tiếp nhận</strong>
            <span>Tập trung ticket, phản hồi và chuyển tuyến hỗ trợ.</span>
          </div>
          <div>
            <strong>3 lựa chọn rõ ràng</strong>
            <span>Dễ xác định hành động phù hợp theo nhu cầu thực tế.</span>
          </div>
        </div>
      </div>

      <main className="support-portal__main">
        <aside className="support-portal__guide">
          <h3>Trước khi gửi yêu cầu</h3>
          <ul>
            {checklist.map((item) => (
              <li key={item}>{item}</li>
            ))}
          </ul>
          <Link to={APP_ROUTES.support} className="support-portal__guide-link">
            Mở cổng hỗ trợ ngay
          </Link>
        </aside>

        <div className="support-cards">
          {supportData.map((card) => (
            <div className="support-card" key={card.id}>
              <div className="support-card__icon">{card.icon}</div>
              <h2 className="support-card__title">{card.title}</h2>
              <p className="support-card__desc">{card.description}</p>
              <Link to={card.link} className="support-card__link">
                {card.action}
              </Link>
            </div>
          ))}
        </div>
      </main>

      <footer className="support-footer">
        <div className="support-footer__container">
          <div className="support-footer__left">
            © 2024 TDMU AI System. All rights reserved.
          </div>
          <div className="support-footer__right">
            <Link to={APP_ROUTES.privacy} className="support-footer__link">Chính sách bảo mật</Link>
            <Link to={APP_ROUTES.terms} className="support-footer__link">Điều khoản sử dụng</Link>
            <Link to={APP_ROUTES.support} className="support-footer__link">Yêu cầu hỗ trợ</Link>
          </div>
        </div>
      </footer>

      <button className="floating-close-btn" aria-label="Đóng cửa sổ" type="button" onClick={() => navigate(APP_ROUTES.home)}>
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
          <line x1="18" y1="6" x2="6" y2="18"></line>
          <line x1="6" y1="6" x2="18" y2="18"></line>
        </svg>
      </button>
    </div>
  );
}
