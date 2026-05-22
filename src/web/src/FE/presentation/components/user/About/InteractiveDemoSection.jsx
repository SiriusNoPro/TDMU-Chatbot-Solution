import React, { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import { buildSupportPrefillUrl } from '../../../../../utils/searchRouting';
import './InteractiveDemoSection.css';

const InteractiveDemoSection = () => {
  const navigate = useNavigate();
  const [message, setMessage] = useState('');

  const openSupport = (value = message) => {
    const text = String(value || '').trim() || 'Hôm nay có sự kiện gì ở trường không?';
    navigate(buildSupportPrefillUrl(text, { source: 'interactive-demo' }));
  };

  return (
    <section className="interactive-demo">
      <div className="interactive-demo__container">
        <h2 className="interactive-demo__title">Trải nghiệm tương tác thực tế</h2>

        <div className="interactive-demo__chat">
          <div className="interactive-demo__header">
            <div className="interactive-demo__header-left">
              <div className="interactive-demo__avatar">
                <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                  <path d="M12 8V4H8"></path>
                  <rect width="16" height="12" x="4" y="8" rx="2"></rect>
                  <path d="M2 14h2"></path>
                  <path d="M20 14h2"></path>
                  <path d="M15 13v2"></path>
                  <path d="M9 13v2"></path>
                </svg>
              </div>
              <div className="interactive-demo__meta">
                <span className="interactive-demo__name">TDMU AI Chatbot</span>
                <span className="interactive-demo__status">Sẵn sàng hỗ trợ bạn</span>
              </div>
            </div>
          </div>

          <div className="interactive-demo__body">
            <div className="interactive-demo__row interactive-demo__row--user">
              <div className="interactive-demo__bubble interactive-demo__bubble--user">
                Phòng E1.201 ở đâu vậy bạn?
              </div>
            </div>

            <div className="interactive-demo__row interactive-demo__row--assistant">
              <div className="interactive-demo__assistant-wrap">
                <div className="interactive-demo__assistant-icon">
                  <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                    <path d="M12 8V4H8"></path>
                    <rect width="16" height="12" x="4" y="8" rx="2"></rect>
                    <path d="M15 13v2"></path>
                    <path d="M9 13v2"></path>
                  </svg>
                </div>
                <div className="interactive-demo__bubble interactive-demo__bubble--assistant">
                  Phòng E1.201 nằm trong dãy E1 và đã có trên bản đồ khuôn viên. Bạn cần tôi chỉ đường trên bản đồ không?
                </div>
              </div>
            </div>

            <div className="interactive-demo__row interactive-demo__row--user">
              <div className="interactive-demo__bubble interactive-demo__bubble--user">
                Hôm nay có sự kiện gì ở trường không?
              </div>
            </div>
          </div>

          <div className="interactive-demo__footer">
            <input
              type="text"
              className="interactive-demo__input"
              placeholder="Nhập câu hỏi tại đây..."
              value={message}
              onChange={(event) => setMessage(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === 'Enter') {
                  event.preventDefault();
                  openSupport();
                }
              }}
            />
            <button className="interactive-demo__send" type="button" onClick={() => openSupport()}>Gửi</button>
          </div>
        </div>

        <div className="interactive-demo__cta-wrap">
          <Link to={buildSupportPrefillUrl('Tôi muốn bắt đầu trò chuyện với trợ lý TDMU AI.', { source: 'interactive-demo-cta' })} className="interactive-demo__cta">
            Trò chuyện ngay
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
              <path d="M5 12h14"></path>
              <path d="M12 5l7 7-7 7"></path>
            </svg>
          </Link>
        </div>
      </div>
    </section>
  );
};

export default InteractiveDemoSection;
