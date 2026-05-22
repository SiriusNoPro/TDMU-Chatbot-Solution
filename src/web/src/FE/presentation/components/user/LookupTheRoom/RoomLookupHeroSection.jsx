/* eslint-disable react-hooks/set-state-in-effect */
import React, { useEffect, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { APP_ROUTES, buildUrl } from '../../../../../utils/appRoutes';
import { detectRoomLookupMode } from '../../../../../utils/searchRouting';
import './RoomLookupHeroSection.css';

const FILTERS = [
  { label: 'Tất cả', value: 'all' },
  { label: 'Theo phòng', value: 'room' },
  { label: 'Theo lớp', value: 'class' },
  { label: 'Theo môn', value: 'course' },
  { label: 'Theo tòa', value: 'building' },
];

const SUGGESTIONS = [
  { label: 'E1.201', mode: 'room' },
  { label: 'SE101 - Nhập môn AI', mode: 'course' },
  { label: 'HP001', mode: 'class' },
  { label: 'Tòa E1', mode: 'building' },
];

const RoomLookupHeroSection = () => {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const [query, setQuery] = useState(searchParams.get('q') || '');
  const [activeFilter, setActiveFilter] = useState(searchParams.get('mode') || detectRoomLookupMode(searchParams.get('q') || ''));

  useEffect(() => {
    const nextQuery = searchParams.get('q') || '';
    setQuery(nextQuery);
    setActiveFilter(searchParams.get('mode') || detectRoomLookupMode(nextQuery));
  }, [searchParams]);

  const placeholder = useMemo(() => {
    if (activeFilter === 'class') return 'Nhập mã lớp học phần hoặc lớp...';
    if (activeFilter === 'course') return 'Nhập mã môn hoặc tên học phần...';
    if (activeFilter === 'building') return 'Nhập tên tòa nhà hoặc block...';
    return 'Nhập mã phòng, môn học hoặc tòa nhà...';
  }, [activeFilter]);

  const runSearch = (nextQuery = query, nextMode = activeFilter) => {
    const trimmed = String(nextQuery || '').trim();
    const mode = nextMode === 'all' && trimmed ? detectRoomLookupMode(trimmed) : nextMode;
    navigate(buildUrl(APP_ROUTES.roomLookup, { q: trimmed, mode }));
  };

  return (
    <section className="room-lookup-hero">
      <div className="room-lookup-hero__top">
        <div className="room-lookup-hero__container">
          <div className="room-lookup-hero__content">
            <h1 className="room-lookup-hero__title">Tra cứu phòng học</h1>
            <p className="room-lookup-hero__description">
              Hệ thống thông minh giúp bạn tìm kiếm vị trí, lịch trình và trạng thái sử dụng của tất cả các phòng học tại Đại học Thủ Dầu Một.
            </p>
          </div>
        </div>
      </div>

      <div className="room-lookup-hero__bottom">
        <div className="room-lookup-hero__container">
          <div className="room-lookup-hero__search-wrap">
            <div className="room-lookup-hero__search-card">
              <div className="room-lookup-hero__search-row">
                <svg
                  className="room-lookup-hero__search-icon"
                  xmlns="http://www.w3.org/2000/svg"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  strokeWidth="2.5"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                >
                  <circle cx="11" cy="11" r="8"></circle>
                  <line x1="21" y1="21" x2="16.65" y2="16.65"></line>
                </svg>
                <input
                  type="text"
                  className="room-lookup-hero__search-input"
                  placeholder={placeholder}
                  value={query}
                  onChange={(event) => setQuery(event.target.value)}
                  onKeyDown={(event) => {
                    if (event.key === 'Enter') {
                      event.preventDefault();
                      runSearch();
                    }
                  }}
                />
                <button type="button" className="room-lookup-hero__search-btn" onClick={() => runSearch()}>
                  Tra cứu
                </button>
              </div>

              <div className="room-lookup-hero__quick">
                <span className="room-lookup-hero__quick-label">GỢI Ý NHANH:</span>
                <div className="room-lookup-hero__quick-chips">
                  {SUGGESTIONS.map((chip) => (
                    <button
                      key={`${chip.mode}-${chip.label}`}
                      type="button"
                      className="room-lookup-hero__chip"
                      onClick={() => {
                        setQuery(chip.label);
                        setActiveFilter(chip.mode);
                        runSearch(chip.label, chip.mode);
                      }}
                    >
                      {chip.label}
                    </button>
                  ))}
                </div>
              </div>

              <div className="room-lookup-hero__filters">
                {FILTERS.map((filter) => (
                  <button
                    type="button"
                    key={filter.value}
                    className={`room-lookup-hero__filter ${activeFilter === filter.value ? 'room-lookup-hero__filter--active' : ''}`}
                    onClick={() => {
                      setActiveFilter(filter.value);
                      runSearch(query, filter.value);
                    }}
                  >
                    {filter.label}
                  </button>
                ))}
              </div>

            </div>
          </div>

        </div>
      </div>
    </section>
  );
};

export default RoomLookupHeroSection;
