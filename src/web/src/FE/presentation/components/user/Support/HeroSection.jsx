import React from 'react';
import './HeroSection.css';

const HeroSection = () => {
  return (
    <section className="hero-section">
      <div className="hero-section__container">
        <div className="hero-section__content">
          <h1 className="hero-section__title">Trung tâm hỗ trợ</h1>
          <p className="hero-section__description">
            Chúng tôi ở đây để giúp bạn tối ưu hóa trải nghiệm với hệ thống TDMU AI. Mọi vấn đề về tài khoản, tra cứu thông tin hoặc phản hồi lỗi kỹ thuật sẽ được xử lý tận tâm và nhanh chóng.
          </p>
        </div>
      </div>
    </section>
  );
};

export default HeroSection;