import React, { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { resolveQuickSearchUrl } from '../../../../../utils/searchRouting';
import './SearchBox.css';

const AiSearchBox = () => {
  const [keyword, setKeyword] = useState('');
  const navigate = useNavigate();

  const submitSearch = () => {
    navigate(resolveQuickSearchUrl(keyword));
  };

  return (
    <div className="ai-search-wrapper">
      <div className="ai-search-inner">
        <svg 
          className="ai-search-icon" 
          viewBox="0 0 24 24" 
          fill="none" 
          stroke="currentColor" 
          strokeWidth="2" 
          strokeLinecap="round" 
          strokeLinejoin="round"
        >
          <circle cx="11" cy="11" r="8" />
          <line x1="21" y1="21" x2="16.65" y2="16.65" />
        </svg>
        
        <input 
          type="text" 
          className="ai-search-input" 
          placeholder="Hỏi AI về phòng học, học phí hoặc thủ tục..."
          value={keyword}
          onChange={(event) => setKeyword(event.target.value)}
          onKeyDown={(event) => {
            if (event.key === 'Enter') {
              event.preventDefault();
              submitSearch();
            }
          }}
        />
        
        <button className="ai-search-button" type="button" onClick={submitSearch}>
          Tìm kiếm
        </button>
      </div>
    </div>
  );
};

export default AiSearchBox;
