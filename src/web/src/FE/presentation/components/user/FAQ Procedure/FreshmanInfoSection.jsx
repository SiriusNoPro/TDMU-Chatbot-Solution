import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { contentApi } from '../../../../../services/api';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import { downloadTextFile } from '../../../../../utils/downloads';
import { notifyError, notifySuccess } from '../../../../../utils/feedback';
import './FreshmanInfoSection.css';

const fallbackChecklist = [
  'Giấy báo nhập học (Bản chính)',
  'Học bạ THPT (Bản sao công chứng)',
  'Giấy khai sinh & CCCD',
  'Ảnh thẻ 3x4 (4 tấm)',
];

const FreshmanInfoSection = () => {
  const navigate = useNavigate();
  const [downloading, setDownloading] = useState(false);

  const handleDownload = async () => {
    setDownloading(true);
    try {
      const [checklists, steps, schedules, tuition] = await Promise.allSettled([
        contentApi.admissionChecklists(),
        contentApi.admissionSteps(),
        contentApi.admissionSchedules(),
        contentApi.tuitionPolicies(),
      ]);

      const checklistItems = checklists.status === 'fulfilled' && Array.isArray(checklists.value) && checklists.value.length
        ? checklists.value.map((item) => item.name || item.title || item.documentName || item.description).filter(Boolean)
        : fallbackChecklist;
      const admissionSteps = steps.status === 'fulfilled' && Array.isArray(steps.value) ? steps.value : [];
      const admissionSchedules = schedules.status === 'fulfilled' && Array.isArray(schedules.value) ? schedules.value : [];
      const tuitionPolicies = tuition.status === 'fulfilled' && Array.isArray(tuition.value) ? tuition.value : [];

      const content = [
        '# Danh mục tân sinh viên TDMU',
        '',
        '## Hồ sơ nhập học',
        ...checklistItems.map((item, index) => `${index + 1}. ${item}`),
        '',
        '## Các bước nhập học',
        ...(admissionSteps.length
          ? admissionSteps.map((item, index) => `${index + 1}. ${item.name || item.title || `Bước ${index + 1}`}${item.description ? ` - ${item.description}` : ''}`)
          : ['1. Kê khai trực tuyến', '2. Chuẩn bị hồ sơ', '3. Nộp hồ sơ trực tiếp tại trường']),
        '',
        '## Lịch trình',
        ...(admissionSchedules.length
          ? admissionSchedules.map((item) => `- ${item.title || item.name || 'Mốc thời gian'}${item.startDate || item.endDate ? ` (${item.startDate || '?'} - ${item.endDate || '?'})` : ''}`)
          : ['- 15/08 - 25/08: Kê khai trực tuyến', '- 26/08 - 30/08: Nộp hồ sơ trực tiếp']),
        '',
        '## Học phí tham khảo',
        ...(tuitionPolicies.length
          ? tuitionPolicies.slice(0, 8).map((item) => `- ${item.title || item.programName || 'Chính sách học phí'}${item.year ? ` (${item.year})` : ''}`)
          : ['- Tra cứu tại mục FAQ & Thủ tục với từ khóa: học phí']),
        '',
        'Tệp được xuất từ giao diện TDMU AI.',
      ].join('\n');

      downloadTextFile('tdmu-danh-muc-tan-sinh-vien.md', content, 'text/markdown;charset=utf-8');
      notifySuccess('Đã tải danh mục tân sinh viên.', 'Tải file thành công');
    } catch (error) {
      notifyError(error.message || 'Không tạo được file tải xuống.', 'Tải file thất bại');
      navigate(APP_ROUTES.notFound);
    } finally {
      setDownloading(false);
    }
  };

  return (
    <section className="freshman-info" id="freshman-info-section">
      <div className="freshman-info__container">
        <div className="freshman-info__header">
          <h2 className="freshman-info__title">Cổng thông tin Tân sinh viên</h2>
          <p className="freshman-info__subtitle">
            Mọi thông tin cần thiết để bạn bắt đầu hành trình tại TDMU một cách thuận lợi nhất.
          </p>
        </div>

        <div className="freshman-info__grid">
          <div className="freshman-checklist">
            <div className="freshman-checklist__top">
              <h3 className="freshman-checklist__title">Hồ sơ nhập học</h3>
              <span className="freshman-checklist__badge">BẮT BUỘC</span>
            </div>

            <ul className="freshman-checklist__list">
              <li className="freshman-checklist__item freshman-checklist__item--done">
                <span className="freshman-checklist__icon">
                  <svg viewBox="0 0 24 24" fill="#22C55E">
                    <path d="M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm-2 15l-5-5 1.41-1.41L10 14.17l7.59-7.59L19 8l-9 9z" />
                  </svg>
                </span>
                Giấy báo nhập học (Bản chính)
              </li>
              <li className="freshman-checklist__item freshman-checklist__item--done">
                <span className="freshman-checklist__icon">
                  <svg viewBox="0 0 24 24" fill="#22C55E">
                    <path d="M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm-2 15l-5-5 1.41-1.41L10 14.17l7.59-7.59L19 8l-9 9z" />
                  </svg>
                </span>
                Học bạ THPT (Bản sao công chứng)
              </li>
              <li className="freshman-checklist__item freshman-checklist__item--done">
                <span className="freshman-checklist__icon">
                  <svg viewBox="0 0 24 24" fill="#22C55E">
                    <path d="M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm-2 15l-5-5 1.41-1.41L10 14.17l7.59-7.59L19 8l-9 9z" />
                  </svg>
                </span>
                Giấy khai sinh & CCCD
              </li>
              <li className="freshman-checklist__item freshman-checklist__item--pending">
                <span className="freshman-checklist__icon">
                  <svg viewBox="0 0 24 24" fill="none" stroke="#9CA3AF" strokeWidth="2">
                    <circle cx="12" cy="12" r="10" />
                  </svg>
                </span>
                Ảnh thẻ 3x4 (4 tấm)
              </li>
            </ul>

            <button className="freshman-checklist__button" type="button" onClick={handleDownload}>
              {downloading ? 'Đang tạo file...' : 'Tải danh mục đầy đủ'}
            </button>
          </div>

          <div className="freshman-schedule">
            <h3 className="freshman-schedule__title">Lịch trình nhập học 2024</h3>

            <div className="freshman-schedule__body">
              <div className="freshman-schedule__event freshman-schedule__event--top">
                <div className="freshman-schedule__event-icon">
                  <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#FFFFFF" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                    <rect x="3" y="3" width="18" height="18" rx="2" ry="2"></rect>
                    <line x1="3" y1="9" x2="21" y2="9"></line>
                    <line x1="9" y1="21" x2="9" y2="9"></line>
                  </svg>
                </div>
                <div className="freshman-schedule__event-content">
                  <div className="freshman-schedule__event-head">
                    <span className="freshman-schedule__event-date">15/08 - 25/08</span>
                    <span className="freshman-schedule__event-tag freshman-schedule__event-tag--blue">KÊ KHAI TRỰC TUYẾN</span>
                  </div>
                  <p className="freshman-schedule__event-text">
                    Sinh viên truy cập cổng thông tin để cập nhật lý lịch và đăng ký dịch vụ.
                  </p>
                </div>
              </div>

              <div className="freshman-schedule__marker">
                <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="#9CA3AF" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round">
                  <circle cx="12" cy="12" r="3"></circle>
                </svg>
              </div>

              <div className="freshman-schedule__event freshman-schedule__event--bottom">
                <div className="freshman-schedule__event-content">
                  <div className="freshman-schedule__event-head">
                    <span className="freshman-schedule__event-date">26/08 - 30/08</span>
                    <span className="freshman-schedule__event-tag freshman-schedule__event-tag--gray">NỘP HỒ SƠ TRỰC TIẾP</span>
                  </div>
                  <p className="freshman-schedule__event-text">
                    Tại Nhà E1 khu vực sảnh chính. Mang theo đầy đủ bản chính để đối chiếu.
                  </p>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
};

export default FreshmanInfoSection;
