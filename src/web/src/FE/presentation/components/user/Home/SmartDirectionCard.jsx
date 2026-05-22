import React from 'react';
import { useNavigate } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import './SmartDirectionCard.css';

const SmartDirectionCard = () => {
  const navigate = useNavigate();

  return (
    <section className="smart-direction">
      <div className="smart-direction__card">
        <div className="smart-direction__left">
          <div className="smart-direction__badge">
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor" className="badge-icon">
              <path fillRule="evenodd" d="M11.54 22.351l.07.04.028.016a.76.76 0 00.723 0l.028-.015.071-.041a16.975 16.975 0 001.144-.742 19.58 19.58 0 002.683-2.282c1.944-1.99 3.963-4.98 3.963-8.827a8.25 8.25 0 00-16.5 0c0 3.846 2.02 6.837 3.963 8.827a19.58 19.58 0 002.682 2.282 16.975 16.975 0 001.145.742zM12 13.5a3 3 0 100-6 3 3 0 000 6z" clipRule="evenodd" />
            </svg>
            CHỈ ĐƯỜNG THÔNG MINH
          </div>

          <h2 className="smart-direction__title">
            Không bao giờ lạc đường tại<br />TDMU
          </h2>

          <p className="smart-direction__desc">
            AI của chúng tôi tích hợp bản đồ số chi tiết từng ngóc ngách cơ sở 1. Tìm Building A1, E1 hay Hội trường lớn chỉ trong vài giây.
          </p>

          <div className="smart-direction__features">
            <div className="smart-direction__feature">
              <div className="smart-direction__feature-icon">
                <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" d="M9 6.75V15m6-6v8.25m.503 3.498l4.875-2.437c.381-.19.622-.58.622-1.006V4.82c0-.836-.88-1.38-1.628-1.006l-3.869 1.934c-.317.159-.69.159-1.006 0L9.503 3.252a1.125 1.125 0 00-1.006 0L3.622 5.689C3.24 5.88 3 6.27 3 6.695V19.18c0 .836.88 1.38 1.628 1.006l3.869-1.934c.317-.159.69-.159 1.006 0l4.994 2.497c.317.158.69.158 1.006 0z" />
                </svg>
              </div>
              <div className="smart-direction__feature-text">
                <div className="smart-direction__feature-title">Tìm đường đi ngắn nhất</div>
                <div>Tối ưu thời gian di chuyển giữa các tiết học</div>
              </div>
            </div>

            <div className="smart-direction__feature">
              <div className="smart-direction__feature-icon">
                <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" d="M2.25 21h19.5m-18-18v18m10.5-18v18m6-13.5V21M6.75 6.75h.75m-.75 3h.75m-.75 3h.75m3-6h.75m-.75 3h.75m-.75 3h.75M6.75 21v-3.375c0-.621.504-1.125 1.125-1.125h2.25c.621 0 1.125.504 1.125 1.125V21M3 3h12m-.75 4.5H21m-3.75 3.75h.008v.008h-.008v-.008zm0 3h.008v.008h-.008v-.008zm0 3h.008v.008h-.008v-.008z" />
                </svg>
              </div>
              <div className="smart-direction__feature-text">
                <div className="smart-direction__feature-title">Thông tin tòa nhà</div>
                <div>Chi tiết vị trí phòng học và các phòng chức năng</div>
              </div>
            </div>
          </div>

          <button className="smart-direction__button" type="button" onClick={() => navigate(APP_ROUTES.map)}>
            Mở bản đồ trực tuyến
          </button>
        </div>

        <div className="smart-direction__right">
          <div className="smart-direction__image-wrap">
            <img
              src="https://images.unsplash.com/photo-1524661135-423995f22d0b?q=80&w=800&auto=format&fit=crop"
              alt="TDMU Campus Map Mockup"
              className="smart-direction__image"
            />

            <div className="smart-direction__location-card">
              <div className="smart-direction__location-left">
                <div className="smart-direction__location-icon">
                  <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor">
                    <circle cx="12" cy="12" r="6" />
                    <circle cx="12" cy="12" r="10" fillOpacity="0.3" />
                  </svg>
                </div>
                <div>
                  <div className="smart-direction__location-label">VỊ TRÍ HIỆN TẠI</div>
                  <div className="smart-direction__location-name">Cổng chính TDMU</div>
                </div>
              </div>
              <div className="smart-direction__location-more">
                <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor" width="20" height="20">
                  <path strokeLinecap="round" strokeLinejoin="round" d="M12 6.75a.75.75 0 110-1.5.75.75 0 010 1.5zM12 12.75a.75.75 0 110-1.5.75.75 0 010 1.5zM12 18.75a.75.75 0 110-1.5.75.75 0 010 1.5z" />
                </svg>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
};

export default SmartDirectionCard;
