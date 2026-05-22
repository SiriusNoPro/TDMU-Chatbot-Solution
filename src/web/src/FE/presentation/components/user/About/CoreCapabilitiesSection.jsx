import React from 'react';
import './CoreCapabilitiesSection.css';

const CoreCapabilitiesSection = () => {
  const capabilities = [
    {
      id: 1,
      title: "Hệ thống FAQ",
      text: "Giải đáp hàng ngàn câu hỏi thường gặp về học tập và đời sống sinh viên.",
      icon: (
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" stroke="currentColor">
          <circle cx="12" cy="12" r="10"/>
          <path d="M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3"/>
          <line x1="12" y1="17" x2="12.01" y2="17"/>
        </svg>
      )
    },
    {
      id: 2,
      title: "Thủ tục nhập học",
      text: "Hướng dẫn chi tiết từng bước cho tân sinh viên hoàn thành hồ sơ.",
      icon: (
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" stroke="currentColor">
          <path d="M14.5 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V7.5L14.5 2z"/>
          <polyline points="14 2 14 8 20 8"/>
          <line x1="16" y1="13" x2="8" y2="13"/>
          <line x1="16" y1="17" x2="8" y2="17"/>
          <line x1="10" y1="9" x2="8" y2="9"/>
        </svg>
      )
    },
    {
      id: 3,
      title: "Tra cứu phòng",
      text: "Tìm kiếm vị trí chính xác của bất kỳ phòng học nào trên khuôn viên.",
      icon: (
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" stroke="currentColor">
          <rect x="4" y="2" width="16" height="20" rx="2" ry="2"/>
          <path d="M9 22v-4h6v4"/>
          <path d="M8 6h.01"/>
          <path d="M16 6h.01"/>
          <path d="M12 6h.01"/>
          <path d="M12 10h.01"/>
          <path d="M12 14h.01"/>
          <path d="M16 10h.01"/>
          <path d="M16 14h.01"/>
          <path d="M8 10h.01"/>
          <path d="M8 14h.01"/>
        </svg>
      )
    },
    {
      id: 4,
      title: "Bản đồ & Chỉ đường",
      text: "Tích hợp dẫn đường thông minh giữa các block và cơ sở.",
      icon: (
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" stroke="currentColor">
          <polygon points="3 6 9 3 15 6 21 3 21 18 15 21 9 18 3 21"/>
          <line x1="9" y1="3" x2="9" y2="18"/>
          <line x1="15" y1="6" x2="15" y2="21"/>
        </svg>
      )
    },
    {
      id: 5,
      title: "Lịch học & Thi",
      text: "Đồng bộ cá nhân hóa lịch học và thi cho từng mã sinh viên.",
      icon: (
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" stroke="currentColor">
          <rect x="3" y="4" width="18" height="18" rx="2" ry="2"/>
          <line x1="16" y1="2" x2="16" y2="6"/>
          <line x1="8" y1="2" x2="8" y2="6"/>
          <line x1="3" y1="10" x2="21" y2="10"/>
        </svg>
      )
    },
    {
      id: 6,
      title: "Hỗ trợ Ticket",
      text: "Gửi yêu cầu hỗ trợ trực tiếp đến các phòng ban chịu trách nhiệm.",
      icon: (
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" stroke="currentColor">
          <path d="M2 9a3 3 0 0 1 0 6v2a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-2a3 3 0 0 1 0-6V7a2 2 0 0 0-2-2H4a2 2 0 0 0-2 2Z"/>
          <path d="M13 5v2"/>
          <path d="M13 17v2"/>
          <path d="M13 11v2"/>
        </svg>
      )
    },
    {
      id: 7,
      title: "Góp ý & Phản hồi",
      text: "Tiếp nhận ý kiến đóng góp để không ngừng cải thiện chất lượng dịch vụ.",
      icon: (
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" stroke="currentColor">
          <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/>
        </svg>
      )
    },
    {
      id: 8,
      title: "AI Chatbot",
      text: "Trí tuệ nhân tạo hiểu ngôn ngữ tự nhiên, phản hồi trong 1 giây.",
      icon: (
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" stroke="currentColor">
          <rect x="3" y="11" width="18" height="10" rx="2"/>
          <circle cx="12" cy="5" r="2"/>
          <path d="M12 7v4"/>
          <line x1="8" y1="16" x2="8" y2="16"/>
          <line x1="16" y1="16" x2="16" y2="16"/>
        </svg>
      )
    }
  ];

  return (
    <section className="core-capabilities" id="about-core-capabilities">
      <div className="core-capabilities__container">
        
        <div className="core-capabilities__header">
          <h2 className="core-capabilities__title">Tính năng cốt lõi</h2>
          <div className="core-capabilities__underline"></div>
        </div>

        <div className="core-capabilities__board">
          <div className="core-capabilities__grid">
            {capabilities.map((item) => (
              <div key={item.id} className="capability-item">
                <div className="capability-item__icon">
                  {item.icon}
                </div>
                <h3 className="capability-item__title">{item.title}</h3>
                <p className="capability-item__text">{item.text}</p>
              </div>
            ))}
          </div>
        </div>

      </div>
    </section>
  );
};

export default CoreCapabilitiesSection;