import React from 'react';
import { Link } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import './FooterSection.css';

const FooterSection = () => {
  return (
    <footer className="system-footer">
      <div className="system-footer__container">
        <div className="system-footer__top">
          <Link to={APP_ROUTES.support} className="system-footer__card">
            <div className="system-footer__icon system-footer__icon--primary">
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" d="M16.5 6v.75m0 3v.75m0 3v.75m0 3V18m-9-5.25h5.25M7.5 15h3M3.375 5.25c-.621 0-1.125.504-1.125 1.125v3.026a2.999 2.999 0 010 5.198v3.026c0 .621.504 1.125 1.125 1.125h17.25c.621 0 1.125-.504 1.125-1.125v-3.026a2.999 2.999 0 010-5.198V6.375c0-.621-.504-1.125-1.125-1.125H3.375z" />
              </svg>
            </div>
            <div className="system-footer__card-content">
              <h4 className="system-footer__card-title">Gửi Ticket Hỗ Trợ</h4>
              <p className="system-footer__card-text">
                Gửi yêu cầu hỗ trợ nếu AI chưa giải quyết được vấn đề của bạn.
              </p>
            </div>
          </Link>

          <Link to={APP_ROUTES.support} className="system-footer__card">
            <div className="system-footer__icon system-footer__icon--secondary">
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" d="M7.5 8.25h9m-9 3H12m-9.75 1.51c0 1.6 1.123 2.994 2.707 3.227 1.129.166 2.27.293 3.423.379.35.026.67.21.865.501L12 21l2.755-4.133a1.14 1.14 0 01.865-.501 48.172 48.172 0 003.423-.379c1.584-.233 2.707-1.626 2.707-3.228V6.741c0-1.602-1.123-2.995-2.707-3.228A48.394 48.394 0 0012 3c-2.392 0-4.744.175-7.043.513C3.373 3.746 2.25 5.14 2.25 6.741v6.018z" />
              </svg>
            </div>
            <div className="system-footer__card-content">
              <h4 className="system-footer__card-title">Góp Ý Hệ Thống</h4>
              <p className="system-footer__card-text">
                Hãy cho chúng tôi biết trải nghiệm của bạn để TDMU AI ngày càng hoàn thiện.
              </p>
            </div>
          </Link>
        </div>

        <div className="system-footer__bottom">
          <div className="system-footer__brand">
            <h2 className="system-footer__name">TDMU AI System</h2>
            <p className="system-footer__copyright">
              © 2024 Thủ Dầu Một University. All Rights Reserved.
            </p>
          </div>

          <div className="system-footer__links">
            <Link to={APP_ROUTES.contact} className="system-footer__link">Liên hệ</Link>
            <Link to={APP_ROUTES.privacy} className="system-footer__link">Chính sách bảo mật</Link>
            <Link to={APP_ROUTES.terms} className="system-footer__link">Điều khoản sử dụng</Link>
            <Link to={APP_ROUTES.admissions} className="system-footer__link">Tuyển sinh</Link>
          </div>
        </div>

        <div className="system-footer__sub">
          <p>Powered by TDMU AI Assistant</p>
        </div>
      </div>
    </footer>
  );
};

export default FooterSection;
