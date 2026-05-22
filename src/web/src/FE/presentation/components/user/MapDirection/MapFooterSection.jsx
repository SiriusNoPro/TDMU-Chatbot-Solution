import React from 'react';
import { Link } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import './MapFooterSection.css';

const MapFooterSection = () => {
  return (
    <footer className="map-footer">
      <div className="map-footer__container">
        <div className="map-footer__row">
          <div className="map-footer__brand">
            <h3 className="map-footer__title">TDMU AI Intelligence System</h3>
            <p className="map-footer__copyright">© 2024 TDMU AI Intelligence System. Bảo lưu mọi quyền.</p>
          </div>

          <nav className="map-footer__nav">
            <Link to={APP_ROUTES.privacy} className="map-footer__link">Chính sách bảo mật</Link>
            <Link to={APP_ROUTES.terms} className="map-footer__link">Điều khoản sử dụng</Link>
            <Link to={APP_ROUTES.contact} className="map-footer__link">Liên hệ hệ thống</Link>
          </nav>
        </div>
      </div>
    </footer>
  );
};

export default MapFooterSection;
