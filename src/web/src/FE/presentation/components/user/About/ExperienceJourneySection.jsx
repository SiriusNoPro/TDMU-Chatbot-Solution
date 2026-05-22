import React from 'react';
import './ExperienceJourneySection.css';

const ExperienceJourneySection = () => {
  const steps = [
    { id: 1, label: "Đặt câu hỏi" },
    { id: 2, label: "AI xử lý" },
    { id: 3, label: "Nhận kết quả" },
    { id: 4, label: "Đánh giá" },
    { id: 5, label: "Cải thiện" },
  ];

  return (
    <section className="experience-journey">
      <div className="experience-journey__container">
        
        {/* Phần Header */}
        <div className="experience-journey__header">
          <h2 className="experience-journey__title">Hành trình trải nghiệm</h2>
          <p className="experience-journey__subtitle">Sử dụng chatbot chỉ trong 5 bước đơn giản</p>
        </div>

        {/* Khối Timeline */}
        <div className="experience-journey__timeline-wrapper">
          <div className="experience-journey__timeline">
            
            {/* Đường thẳng chạy ngang */}
            <div className="experience-journey__line"></div>
            
            {/* Các bước */}
            <div className="experience-journey__steps">
              {steps.map((step) => (
                <div key={step.id} className="experience-step">
                  <div className="experience-step__circle">{step.id}</div>
                  <div className="experience-step__label">{step.label}</div>
                </div>
              ))}
            </div>

          </div>
        </div>

      </div>
    </section>
  );
};

export default ExperienceJourneySection;