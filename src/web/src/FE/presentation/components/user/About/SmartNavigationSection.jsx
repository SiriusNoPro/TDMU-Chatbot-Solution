import React from 'react';
import { useNavigate } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import './SmartNavigationSection.css';

const SmartNavigationSection = () => {
  const navigate = useNavigate();
  const features = [
    'Hiển thị thông tin block nhà theo mã màu',
    'Định vị GPS thời gian thực (trên thiết bị di động)',
    'Tra cứu chức năng các khu vực chức năng',
  ];

  return (
    <section className="smart-navigation">
      <div className="smart-navigation__container">
        <div className="smart-navigation__card">
          <div className="smart-navigation__content">
            <h2 className="smart-navigation__title">Định vị & Tìm đường thông minh</h2>

            <p className="smart-navigation__description">
              Không còn lạc đường tại TDMU. Hệ thống bản đồ tích hợp cung cấp lộ trình đi bộ ngắn nhất giữa các tòa nhà và vị trí chính xác của từng phòng học chuyên dụng.
            </p>

            <ul className="smart-navigation__features">
              {features.map((feature, index) => (
                <li key={index} className="smart-navigation__feature">
                  <div className="smart-navigation__feature-icon">
                    <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2.5} stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" d="M4.5 12.75l6 6 9-13.5" />
                    </svg>
                  </div>
                  <span>{feature}</span>
                </li>
              ))}
            </ul>

            <button className="smart-navigation__button" type="button" onClick={() => navigate(APP_ROUTES.map)}>
              Xem bản đồ trực tuyến
            </button>
          </div>

          <div className="smart-navigation__media">
            <img
              src="https://images.unsplash.com/photo-1524661135-423995f22d0b?q=80&w=800&auto=format&fit=crop"
              alt="TDMU Smart Map Mockup"
              className="smart-navigation__image"
            />
          </div>
        </div>
      </div>
    </section>
  );
};

export default SmartNavigationSection;
