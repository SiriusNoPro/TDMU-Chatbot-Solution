import React from 'react';
import './WhyUseSection.css';

const WhyUseSection = () => {
  const reasons = [
    {
      id: 1,
      title: "Hỗ trợ 24/7",
      text: "Bất kể ngày hay đêm, chatbot luôn sẵn sàng trả lời ngay lập tức."
    },
    {
      id: 2,
      title: "Thông tin chính thống",
      text: "Tránh tin giả, thông tin được xác thực từ cổng thông tin TDMU."
    },
    {
      id: 3,
      title: "Tiết kiệm thời gian",
      text: "Không cần xếp hàng chờ đợi tại các văn phòng một cửa."
    }
  ];

  return (
    <section className="why-use">
      <div className="why-use__container">
        
        <h2 className="why-use__title">Tại sao nên sử dụng?</h2>

        <div className="why-use__grid">
          {reasons.map((item) => (
            <div key={item.id} className="why-use__card">
              <h3 className="why-use__card-title">{item.title}</h3>
              <p className="why-use__card-text">{item.text}</p>
            </div>
          ))}
        </div>

      </div>
    </section>
  );
};

export default WhyUseSection;