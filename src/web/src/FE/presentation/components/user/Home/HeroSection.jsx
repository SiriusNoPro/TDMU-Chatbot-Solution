import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import { resolveQuickSearchUrl } from '../../../../../utils/searchRouting';
import './HeroSection.css';

const quickTopics = ['Học phí', 'Nhập học', 'I1.101', 'Lịch học'];

const HeroSection = () => {
  const navigate = useNavigate();
  const [keyword, setKeyword] = useState('');

  const handleSearch = () => {
    navigate(resolveQuickSearchUrl(keyword));
  };

  return (
    <section className="hero-section">
      <div className="hero-top">
        <div className="hero-container">
          <div className="hero-main-content">
            <div className="hero-text-block">
              <div className="hero-badge">
                <span className="hero-badge__dot" />
                Trợ lý học vụ, bản đồ số và hỗ trợ sinh viên trên một giao diện
              </div>

              <h1 className="hero-title">
                TDMU AI Chatbot hỗ trợ thông tin, tìm đường và tư vấn cho sinh viên
              </h1>

              <p className="hero-description">
                Tra cứu phòng học, thủ tục, học phí và các câu hỏi học vụ ngay trong một trải nghiệm gọn gàng,
                dễ dùng và phản hồi nhanh cho toàn bộ người dùng trong trường.
              </p>

              <div className="hero-insight-grid">
                <div className="hero-insight-card">
                  <strong>FAQ &amp; thủ tục</strong>
                  <span>Tập trung các câu hỏi phổ biến, hồ sơ và lộ trình nhập học.</span>
                </div>
                <div className="hero-insight-card">
                  <strong>Bản đồ khuôn viên</strong>
                  <span>Tìm tuyến đi bộ và điều hướng phòng học trực quan trong campus.</span>
                </div>
                <div className="hero-insight-card">
                  <strong>Hỗ trợ thực tế</strong>
                  <span>Chuyển tiếp ticket hoặc liên hệ đúng đầu mối khi cần xử lý chuyên sâu.</span>
                </div>
              </div>

              <div className="hero-buttons">
                <button className="btn-primary" type="button" onClick={() => navigate(APP_ROUTES.support)}>
                  Bắt đầu trò chuyện
                  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                    <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z" />
                  </svg>
                </button>
                <button className="btn-secondary" type="button" onClick={() => navigate(APP_ROUTES.roomLookup)}>
                  Tra cứu nhanh
                </button>
              </div>
            </div>

            <div className="hero-image-block">
              <img
                src="https://images.unsplash.com/photo-1620712943543-bcc4688e7485?q=80&w=1000&auto=format&fit=crop"
                alt="AI Core"
                className="hero-image"
              />

              <div className="hero-floating-panel">
                <div className="hero-floating-panel__item">
                  <span className="hero-floating-panel__label">Tuyến nổi bật</span>
                  <strong>Khu A đến Khu I</strong>
                </div>
                <div className="hero-floating-panel__item">
                  <span className="hero-floating-panel__label">Tra cứu nhanh</span>
                  <strong>Phòng, FAQ, Hỗ trợ</strong>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <div className="hero-bottom">
        <div className="hero-container">
          <div className="hero-search-wrapper">
            <div className="hero-search-box">
              <div className="hero-search-inner">
                <svg className="search-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                  <circle cx="11" cy="11" r="8" />
                  <line x1="21" y1="21" x2="16.65" y2="16.65" />
                </svg>
                <input
                  type="text"
                  className="search-input"
                  placeholder="Hỏi AI về phòng học, học phí hoặc thủ tục..."
                  value={keyword}
                  onChange={(event) => setKeyword(event.target.value)}
                  onKeyDown={(event) => {
                    if (event.key === 'Enter') {
                      event.preventDefault();
                      handleSearch();
                    }
                  }}
                />
                <button className="btn-search" type="button" onClick={handleSearch}>Tìm kiếm</button>
              </div>

              <div className="hero-search-tags">
                <span className="hero-search-tags__label">Gợi ý nhanh:</span>
                <div className="hero-search-tags__list">
                  {quickTopics.map((item) => (
                    <button key={item} type="button" className="hero-search-tag" onClick={() => navigate(resolveQuickSearchUrl(item))}>
                      {item}
                    </button>
                  ))}
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
};

export default HeroSection;
