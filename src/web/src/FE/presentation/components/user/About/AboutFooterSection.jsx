import React from 'react';
import { Link } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import './AboutFooterSection.css';

const AboutFooterSection = () => {
  return (
    <footer className="about-footer">
      <div className="about-footer__container">
        <div className="about-footer__quote">
          <h2 className="about-footer__quote-title">
            “Kiến tạo tương lai số tại Đại học Thủ Dầu Một”
          </h2>
          <p className="about-footer__quote-text">
            Chúng tôi cam kết không ngừng nâng cấp mô hình ngôn ngữ lớn (LLM) để thấu hiểu người dùng tốt hơn, mang lại trải nghiệm hỗ trợ cá nhân hóa vượt trội, góp phần xây dựng TDMU thành một trung tâm giáo dục thông minh hàng đầu.
          </p>
        </div>

        <div className="about-footer__divider"></div>

        <div className="about-footer__bottom">
          <div className="about-footer__brand">
            <div className="about-footer__brand-top">
              <div className="about-footer__brand-icon">
                <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                  <path d="M12 8V4H8"></path>
                  <rect width="16" height="12" x="4" y="8" rx="2"></rect>
                  <path d="M2 14h2"></path>
                  <path d="M20 14h2"></path>
                  <path d="M15 13v2"></path>
                  <path d="M9 13v2"></path>
                </svg>
              </div>
              <span className="about-footer__brand-name">TDMU AI Chatbot</span>
            </div>
            <p className="about-footer__copyright">
              © 2024 TDMU AI Chatbot System. All rights reserved.
            </p>
          </div>

          <Link to={APP_ROUTES.privacy} className="about-footer__policy">
            Privacy Policy
          </Link>
        </div>
      </div>
    </footer>
  );
};

export default AboutFooterSection;
