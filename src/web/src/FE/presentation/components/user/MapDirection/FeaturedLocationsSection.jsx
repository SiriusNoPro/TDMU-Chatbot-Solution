import React from "react";
import "./FeaturedLocationsSection.css";

const locations = [
  {
    id: 1,
    label: "Cổng trường",
    icon: (
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <path d="M4 22V8a2 2 0 0 1 2-2h12a2 2 0 0 1 2 2v14" />
        <path d="M14 22V12a2 2 0 0 0-4 0v10" />
      </svg>
    ),
  },
  {
    id: 2,
    label: "Bãi xe",
    icon: (
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <circle cx="12" cy="12" r="10" />
        <path d="M9 17V7h4a3 3 0 0 1 0 6H9" />
      </svg>
    ),
  },
  {
    id: 3,
    label: "Hội trường",
    icon: (
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2" />
        <circle cx="9" cy="7" r="4" />
        <path d="M23 21v-2a4 4 0 0 0-3-3.87" />
        <path d="M16 3.13a4 4 0 0 1 0 7.75" />
      </svg>
    ),
  },
  {
    id: 4,
    label: "Thư viện",
    icon: (
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <path d="M2 3h6a4 4 0 0 1 4 4v14a3 3 0 0 0-3-3H2z" />
        <path d="M22 3h-6a4 4 0 0 0-4 4v14a3 3 0 0 1 3-3h7z" />
      </svg>
    ),
  },
  {
    id: 5,
    label: "Văn phòng khoa",
    icon: (
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <rect x="2" y="7" width="20" height="14" rx="2" ry="2" />
        <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16" />
      </svg>
    ),
  },
];

const FeaturedLocationsSection = () => {
  return (
    <section className="featured-locations">
      <div className="featured-locations__container">
        <div className="featured-locations__header">
          <h2 className="featured-locations__title">Địa điểm nổi bật</h2>
          <p className="featured-locations__subtitle">Dễ dàng tìm thấy các tiện ích quan trọng trong khuôn viên</p>
        </div>

        <div className="featured-locations__grid">
          {locations.map((location) => (
            <div key={location.id} className="featured-location-card">
              <div className="featured-location-card__icon-box">
                <span className="featured-location-card__icon">{location.icon}</span>
              </div>
              <span className="featured-location-card__label">{location.label}</span>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
};

export default FeaturedLocationsSection;
