import React from 'react';
import './MissionVisionAbout.css';

const MissionVisionSection = () => {
  return (
    <section className="mission-vision">
      <div className="mission-vision__container">
        
        {/* Phần Header ở giữa */}
        <div className="mission-vision__header">
          <h2 className="mission-vision__title">Sứ mệnh & Tầm nhìn</h2>
          <p className="mission-vision__description">
            TDMU AI Chatbot không chỉ là một công cụ trả lời tự động, mà là người trợ lý ảo toàn năng, đồng hành cùng mỗi cá nhân tại Đại học Thủ Dầu Một. Chúng tôi hướng đến việc xây dựng một hệ sinh thái số hiện đại, nơi thông tin luôn sẵn sàng trong tầm tay.
          </p>
        </div>

        {/* Khối 3 Card nằm ngang */}
        <div className="mission-vision__grid">
          
          {/* Card 1: Sứ mệnh */}
          <div className="mission-card">
            <div className="mission-card__icon">
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" d="M15.042 21.672L13.684 16.6m0 0l-2.51 2.225.569-9.47 5.227 7.917-3.286-.672zm-7.518-.267A8.25 8.25 0 1120.25 10.5M8.288 14.212A5.25 5.25 0 1117.25 10.5" />
              </svg>
            </div>
            <h3 className="mission-card__title">Sứ mệnh</h3>
            <p className="mission-card__text">
              Số hóa quy trình hỗ trợ sinh viên, giảm thiểu thời gian chờ đợi và nâng cao hiệu quả hành chính.
            </p>
          </div>

          {/* Card 2: Đối tượng */}
          <div className="mission-card">
            <div className="mission-card__icon">
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" d="M15 19.128a9.38 9.38 0 002.625.372 9.337 9.337 0 004.121-.952 4.125 4.125 0 00-7.533-2.493M15 19.128v-.003c0-1.113-.285-2.16-.786-3.07M15 19.128v.106A12.318 12.318 0 018.624 21c-2.331 0-4.512-.645-6.374-1.766l-.001-.109a6.375 6.375 0 0111.964-3.07M12 6.375a3.375 3.375 0 11-6.75 0 3.375 3.375 0 016.75 0zm8.25 2.25a2.625 2.625 0 11-5.25 0 2.625 2.625 0 015.25 0z" />
              </svg>
            </div>
            <h3 className="mission-card__title">Đối tượng</h3>
            <p className="mission-card__text">
              Hỗ trợ đa đối tượng: từ Tân sinh viên bỡ ngỡ đến Giảng viên và Cán bộ quản lý trường.
            </p>
          </div>

          {/* Card 3: Lợi ích */}
          <div className="mission-card">
            <div className="mission-card__icon">
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" d="M9 12.75L11.25 15 15 9.75M21 12c0 1.268-.63 2.39-1.593 3.068a3.745 3.745 0 01-1.043 3.296 3.745 3.745 0 01-3.296 1.043A3.745 3.745 0 0112 21c-1.268 0-2.39-.63-3.068-1.593a3.746 3.746 0 01-3.296-1.043 3.745 3.745 0 01-1.043-3.296A3.745 3.745 0 013 12c0-1.268.63-2.39 1.593-3.068a3.745 3.745 0 011.043-3.296 3.746 3.746 0 013.296-1.043A3.746 3.746 0 0112 3c1.268 0 2.39.63 3.068 1.593a3.746 3.746 0 013.296 1.043 3.746 3.746 0 011.043 3.296A3.745 3.745 0 0121 12z" />
              </svg>
            </div>
            <h3 className="mission-card__title">Lợi ích</h3>
            <p className="mission-card__text">
              Thông tin chính xác, cập nhật liên tục từ dữ liệu gốc của nhà trường, bảo mật tuyệt đối.
            </p>
          </div>

        </div>

      </div>
    </section>
  );
};

export default MissionVisionSection;