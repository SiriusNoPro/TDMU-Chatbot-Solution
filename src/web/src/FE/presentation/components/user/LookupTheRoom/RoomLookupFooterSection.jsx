// RoomLookupFooterSection.jsx
import React from 'react';
import { Link } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import './RoomLookupFooterSection.css';

const RoomLookupFooterSection = () => {
  return (
    <footer className="room-lookup-footer">
      <div className="room-lookup-footer__container">
        
        <div className="room-lookup-footer__top">
          {/* Brand & Description */}
          <div className="room-lookup-footer__brand">
            <h2 className="room-lookup-footer__title">TDMU AI</h2>
            <p className="room-lookup-footer__description">
              Hệ thống trợ lý ảo thông minh hỗ trợ sinh viên<br />
              và giảng viên tại Đại học Thủ Dầu Một.
            </p>
          </div>

          {/* Links Columns */}
          <div className="room-lookup-footer__links">
            <div className="room-lookup-footer__column">
              <h3 className="room-lookup-footer__column-title">LIÊN KẾT</h3>
              <nav className="room-lookup-footer__nav">
                <Link to={APP_ROUTES.home} className="room-lookup-footer__link">Trang chủ</Link>
                <Link to={APP_ROUTES.about} className="room-lookup-footer__link">Giới thiệu</Link>
                <Link to={APP_ROUTES.faq} className="room-lookup-footer__link">FAQ</Link>
              </nav>
            </div>

            <div className="room-lookup-footer__column">
              <h3 className="room-lookup-footer__column-title">PHÁP LÝ</h3>
              <nav className="room-lookup-footer__nav">
                <Link to={APP_ROUTES.privacy} className="room-lookup-footer__link">Privacy Policy</Link>
                <Link to={APP_ROUTES.terms} className="room-lookup-footer__link">Terms of Service</Link>
              </nav>
            </div>

            <div className="room-lookup-footer__column">
              <h3 className="room-lookup-footer__column-title">HỖ TRỢ</h3>
              <nav className="room-lookup-footer__nav">
                <Link to={APP_ROUTES.contact} className="room-lookup-footer__link">Contact Academic Affairs</Link>
                <a href="mailto:hotro@tdmu.edu.vn" className="room-lookup-footer__link">hotro@tdmu.edu.vn</a>
              </nav>
            </div>
          </div>
        </div>

        {/* Divider */}
        <div className="room-lookup-footer__divider"></div>

        {/* Bottom Bar */}
        <div className="room-lookup-footer__bottom">
          <p className="room-lookup-footer__copyright">
            © 2024 Thủ Dầu Một University. All rights reserved.
          </p>
          
          {/* Icons present in the reference image */}
          <div className="room-lookup-footer__icons">
            <svg className="room-lookup-footer__icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round">
              <circle cx="12" cy="8" r="7"></circle>
              <polyline points="8.21 13.89 7 23 12 20 17 23 15.79 13.88"></polyline>
            </svg>
            <svg className="room-lookup-footer__icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round">
              <circle cx="12" cy="12" r="10"></circle>
              <line x1="2" y1="12" x2="22" y2="12"></line>
              <path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"></path>
            </svg>
          </div>
        </div>

      </div>
    </footer>
  );
};

export default RoomLookupFooterSection;