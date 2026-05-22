import React from 'react';
import { useSearchParams } from 'react-router-dom';
import './FaqHeroSection.css';

const CONTENT_SECTION_ID = 'faq-content-section';
const FRESHMAN_SECTION_ID = 'freshman-info-section';
const FAQ_SEARCH_EVENT = 'tdmu:faq-search-change';
const normalizeKeyword = (value) =>
  String(value || '')
    .replace(/\s+/g, ' ')
    .trim()
    .toLocaleLowerCase('vi-VN')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '');

const quickTopics = ['Nhập học', 'Học phí', 'Hồ sơ sinh viên', 'Xác nhận kết quả'];

const FaqProcedureHeroSection = () => {
  const [searchParams] = useSearchParams();
  const [searchValue, setSearchValue] = React.useState('');

  const updateKeyword = React.useCallback((value, options = {}) => {
    const nextValue = String(value || '');
    setSearchValue(nextValue);
    window.dispatchEvent(new CustomEvent(FAQ_SEARCH_EVENT, { detail: { value: nextValue, ...options } }));
  }, []);

  React.useEffect(() => {
    const handleSearchChange = (event) => {
      const nextValue = typeof event?.detail?.value === 'string' ? event.detail.value : '';
      setSearchValue(nextValue);
    };

    window.addEventListener(FAQ_SEARCH_EVENT, handleSearchChange);
    return () => window.removeEventListener(FAQ_SEARCH_EVENT, handleSearchChange);
  }, []);

  React.useEffect(() => {
    const query = searchParams.get('q') || '';
    if (query) {
      updateKeyword(query, { submit: true, fromRoute: true });
      requestAnimationFrame(() => {
        document.getElementById(CONTENT_SECTION_ID)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
      });
    } else {
      updateKeyword('', { fromRoute: true });
    }
  }, [searchParams, updateKeyword]);

  const scrollToSection = (id) => {
    document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  };

  const runSearch = (keyword = searchValue) => {
    updateKeyword(keyword, { submit: true });
    scrollToSection(CONTENT_SECTION_ID);
  };

  return (
    <section className="faq-hero">
      <div className="faq-hero__top">
        <div className="faq-hero__container">
          <div className="faq-hero__grid">
            <div className="faq-hero__content">
              <div className="faq-hero__badge">Tra cứu nhanh · Thông tin rõ ràng · Điều hướng đúng nơi cần đến</div>
              <h1 className="faq-hero__title">
                FAQ &amp; thủ tục dành cho sinh viên, tân sinh viên và người dùng trong trường
              </h1>
              <p className="faq-hero__description">
                Hệ thống hỗ trợ tra cứu thủ tục hành chính, hồ sơ nhập học, học phí và các câu hỏi phổ biến bằng trải nghiệm tìm kiếm ngắn gọn,
                dễ hiểu và dễ thao tác trên mọi thiết bị.
              </p>

              <div className="faq-hero__feature-pills">
                <span>Nhập học</span>
                <span>Học phí</span>
                <span>Hồ sơ</span>
                <span>Hỗ trợ tiếp nhận</span>
              </div>

              <div className="faq-hero__actions">
                <button type="button" className="faq-hero__btn faq-hero__btn--primary" onClick={() => scrollToSection(CONTENT_SECTION_ID)}>
                  Bắt đầu ngay
                </button>
                <button type="button" className="faq-hero__btn faq-hero__btn--secondary" onClick={() => scrollToSection(FRESHMAN_SECTION_ID)}>
                  Xem thông tin tân sinh viên
                </button>
              </div>

              <div className="faq-hero__stats">
                <div className="faq-hero__stat-card">
                  <strong>FAQ</strong>
                  <span>Tổng hợp câu hỏi phổ biến theo chủ đề để dễ lọc và tra cứu.</span>
                </div>
                <div className="faq-hero__stat-card">
                  <strong>Checklist</strong>
                  <span>Hồ sơ nhập học, biểu mẫu và mốc thời gian được gom lại trong cùng luồng.</span>
                </div>
                <div className="faq-hero__stat-card">
                  <strong>AI hỗ trợ</strong>
                  <span>Gợi ý từ khóa và chuyển sang hỗ trợ khi thông tin chưa đủ rõ.</span>
                </div>
              </div>
            </div>

            <div className="faq-hero__media">
              <div className="faq-hero__image-frame">
                <img
                  className="faq-hero__image"
                  src="https://images.unsplash.com/photo-1456513080510-7bf3a84b82f8?auto=format&fit=crop&q=80&w=800"
                  alt="Tài liệu và hồ sơ"
                />

                <div className="faq-hero__floating-card">
                  <svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="#FFFFFF" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                    <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
                    <polyline points="14 2 14 8 20 8" />
                    <line x1="16" y1="13" x2="8" y2="13" />
                    <line x1="16" y1="17" x2="8" y2="17" />
                    <polyline points="10 9 9 9 8 9" />
                  </svg>
                  <div>
                    <strong>Thông tin được gom theo ngữ cảnh</strong>
                    <span>Từ một ô tìm kiếm, người dùng có thể đi đến đúng nội dung hoặc đúng đơn vị hỗ trợ.</span>
                  </div>
                </div>

                <div className="faq-hero__mini-panel">
                  <span className="faq-hero__mini-label">Lộ trình phổ biến</span>
                  <strong>Tra cứu → xác minh hồ sơ → liên hệ hỗ trợ</strong>
                  <p>Giảm thao tác dư và giúp người dùng bám sát từng bước xử lý.</p>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>

      <div className="faq-hero__bottom">
        <div className="faq-hero__container">
          <div className="faq-hero__search-wrap">
            <div className="faq-hero__search-box">
              <div className="faq-hero__search-row">
                <span className="faq-hero__search-icon">
                  <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#8C939D" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
                    <circle cx="11" cy="11" r="8" />
                    <line x1="21" y1="21" x2="16.65" y2="16.65" />
                  </svg>
                </span>
                <input
                  type="text"
                  className="faq-hero__search-input"
                  placeholder="Bạn muốn tìm thủ tục, hồ sơ hay câu hỏi nào?"
                  value={searchValue}
                  onChange={(event) => updateKeyword(event.target.value)}
                  onKeyDown={(event) => {
                    if (event.key === 'Enter') {
                      event.preventDefault();
                      runSearch(event.currentTarget.value);
                    }
                  }}
                />
                <button type="button" className="faq-hero__search-submit" onClick={() => runSearch(searchValue)}>
                  Tìm
                </button>
              </div>

              <div className="faq-hero__suggestions">
                <span className="faq-hero__suggestions-label">Gợi ý nhanh:</span>
                <div className="faq-hero__chip-group">
                  {quickTopics.map((item) => (
                    <button
                      key={item}
                      type="button"
                      className={`faq-hero__chip ${normalizeKeyword(searchValue) === normalizeKeyword(item) ? 'faq-hero__chip--active' : ''}`}
                      onClick={() => runSearch(item)}
                    >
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

export default FaqProcedureHeroSection;
