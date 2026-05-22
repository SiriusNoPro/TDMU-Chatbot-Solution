import React from 'react';
import { useNavigate } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import './HeroSectionAbout.css';

const FEATURES_SECTION_ID = 'about-core-capabilities';

const stats = [
  { value: '24/7', label: 'Hỗ trợ liên tục' },
  { value: '4+', label: 'Nhóm chức năng chính' },
  { value: '1 nền tảng', label: 'Tra cứu tập trung' },
];

const HeroSectionAbout = () => {
  const navigate = useNavigate();

  const scrollToFeatures = () => {
    document.getElementById(FEATURES_SECTION_ID)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  };

  return (
    <section className="hero-about">
      <div className="hero-about__container">
        <div className="hero-about__panel">
          <div className="hero-about__grid">
            <div className="hero-about__content">
              <div className="hero-about__badge">
                <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor" className="badge-icon">
                  <path fillRule="evenodd" d="M9 4.5a.75.75 0 01.721.544l.813 2.846a3.75 3.75 0 002.576 2.576l2.846.813a.75.75 0 010 1.442l-2.846.813a3.75 3.75 0 00-2.576 2.576l-.813 2.846a.75.75 0 01-1.442 0l-.813-2.846a3.75 3.75 0 00-2.576-2.576l-2.846-.813a.75.75 0 010-1.442l2.846-.813A3.75 3.75 0 007.466 7.89l.813-2.846A.75.75 0 019 4.5zM18 1.5a.75.75 0 01.728.568l.258 1.036c.236.94.97 1.674 1.91 1.91l1.036.258a.75.75 0 010 1.456l-1.036.258c-.94.236-1.674.97-1.91 1.91l-.258 1.036a.75.75 0 01-1.456 0l-.258-1.036a2.625 2.625 0 00-1.91-1.91l-1.036-.258a.75.75 0 010-1.456l1.036-.258a2.625 2.625 0 001.91-1.91l.258-1.036A.75.75 0 0118 1.5z" clipRule="evenodd" />
                </svg>
                Hệ thống thông tin đại học tích hợp AI
              </div>

              <h1 className="hero-about__heading">
                Giới thiệu về TDMU <br /> AI Chatbot System
              </h1>

              <p className="hero-about__description">
                Giải pháp hỗ trợ thông minh 24/7 dành cho sinh viên, giảng viên và cán bộ nhà trường.
                Tối ưu trải nghiệm tìm kiếm thông tin, điều hướng trong khuôn viên và kết nối hỗ trợ đúng ngữ cảnh.
              </p>

              <div className="hero-about__feature-pills">
                <span>Bản đồ số khuôn viên</span>
                <span>FAQ &amp; thủ tục</span>
                <span>Tra cứu phòng học</span>
                <span>Cổng hỗ trợ người dùng</span>
              </div>

              <div className="hero-about__stats">
                {stats.map((item) => (
                  <div key={item.label} className="hero-about__stat-card">
                    <strong>{item.value}</strong>
                    <span>{item.label}</span>
                  </div>
                ))}
              </div>

              <div className="hero-about__buttons">
                <button className="btn-primary" type="button" onClick={scrollToFeatures}>Khám phá tính năng</button>
                <button className="btn-secondary" type="button" onClick={() => navigate(APP_ROUTES.support)}>Bắt đầu sử dụng</button>
              </div>
            </div>

            <div className="hero-about__right">
              <div className="hero-about__image-wrapper">
                <img
                  src="https://images.unsplash.com/photo-1531482615713-2afd69097998?q=80&w=800&auto=format&fit=crop"
                  alt="TDMU AI Dashboard"
                  className="hero-about__image"
                />

                <div className="hero-about__floating-card">
                  <div className="hero-about__floating-icon">
                    <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor">
                      <path fillRule="evenodd" d="M11.54 22.351l.07.04.028.016a.76.76 0 00.723 0l.028-.015.071-.041a16.975 16.975 0 001.144-.742 19.58 19.58 0 002.683-2.282c1.944-1.99 3.963-4.98 3.963-8.827a8.25 8.25 0 00-16.5 0c0 3.846 2.02 6.837 3.963 8.827a19.58 19.58 0 002.682 2.282 16.975 16.975 0 001.145.742zM12 13.5a3 3 0 100-6 3 3 0 000 6z" clipRule="evenodd" />
                    </svg>
                  </div>
                  <div className="hero-about__floating-text">
                    <span className="hero-about__floating-title">Tích hợp bản đồ &amp; tìm phòng</span>
                    <span className="hero-about__floating-desc">Từ tra cứu nhanh đến chỉ đường thực tế trong campus</span>
                  </div>
                </div>

                <div className="hero-about__mini-note">
                  <span className="hero-about__mini-note-label">Điểm nhấn</span>
                  <strong>Một giao diện cho toàn bộ hành trình người dùng</strong>
                  <p>Từ câu hỏi ban đầu đến hỗ trợ chuyên sâu đều được định tuyến rõ ràng và dễ thao tác.</p>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
};

export default HeroSectionAbout;
