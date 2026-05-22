import React from 'react';
import { Link } from 'react-router-dom';
import { APP_ROUTES, buildUrl } from '../../../../../utils/appRoutes';
import './FreshmanCornerSection.css';

const FreshmanCornerSection = () => {
  return (
    <section className="freshman-corner">
      <div className="freshman-corner__container">
        <div className="freshman-corner__header">
          <div className="freshman-corner__intro">
            <h2 className="freshman-corner__title">Góc Tân Sinh Viên</h2>
            <p className="freshman-corner__subtitle">
              Mọi thứ bạn cần để bắt đầu hành trình tại TDMU
            </p>
          </div>
          <Link to={`${APP_ROUTES.faq}#freshman-info-section`} className="freshman-corner__header-link">
            Xem tất cả thủ tục
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
              <path d="M5 12h14"></path>
              <path d="M12 5l7 7-7 7"></path>
            </svg>
          </Link>
        </div>

        <div className="freshman-corner__grid">
          <div className="freshman-card">
            <h3 className="freshman-card__title">Checklist Nhập học</h3>
            <div className="freshman-card__divider"></div>
            <ul className="freshman-card__list">
              {['Bản sao Học bạ THPT', 'Giấy chứng nhận tốt nghiệp', 'Giấy khai sinh & CCCD', 'Hình thẻ 3x4 (mới nhất)'].map((item) => (
                <li className="freshman-card__list-item" key={item}>
                  <span className="freshman-card__icon">
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round">
                      <polyline points="20 6 9 17 4 12"></polyline>
                    </svg>
                  </span>
                  {item}
                </li>
              ))}
            </ul>
          </div>

          <div className="freshman-card">
            <h3 className="freshman-card__title">Học phí & Lệ phí</h3>
            <p className="freshman-card__text">
              Tra cứu mức học phí theo tín chỉ cho năm học 2024 - 2025.
            </p>
            <Link to={buildUrl(APP_ROUTES.faq, { q: 'học phí' })} className="freshman-card__link">Xem bảng giá mới nhất</Link>
          </div>

          <div className="freshman-card">
            <h3 className="freshman-card__title">Lịch sinh hoạt công dân</h3>
            <p className="freshman-card__text">
              Đừng bỏ lỡ các buổi phổ biến quy chế quan trọng đầu khóa.
            </p>
            <div className="freshman-card__badge-wrapper">
              <span className="freshman-card__badge">Sắp diễn ra</span>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
};

export default FreshmanCornerSection;
