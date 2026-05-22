import React, { useEffect, useRef, useState } from "react";
import { chatGatewayApi } from "../../../../services/adminGateway";
import useSpeechRecognition from "../../../../hooks/useSpeechRecognition";
import "./AdminMiniChatWidget.css";

const nowLabel = () => new Date().toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
const POSITION_STORAGE_KEY = "tdmu_admin_chat_position";
const DEFAULT_POSITION = { x: 0, y: 0 };

const INITIAL_MESSAGES = [
  { id: 1, sender: "bot", text: "Chào bạn! Tôi là TDMU AI Chatbot.", timestamp: nowLabel() },
  { id: 2, sender: "bot", text: "Tôi có thể hỗ trợ quản trị, tra cứu sự cố, báo cáo nhanh và điều phối ticket. Bạn cần hỗ trợ gì hôm nay?", timestamp: nowLabel() },
];

const readStoredPosition = () => {
  if (typeof window === "undefined") return DEFAULT_POSITION;
  try {
    const raw = window.localStorage.getItem(POSITION_STORAGE_KEY);
    if (!raw) return DEFAULT_POSITION;
    const parsed = JSON.parse(raw);
    if (typeof parsed?.x === "number" && typeof parsed?.y === "number") {
      return parsed;
    }
  } catch {
    // ignore malformed storage
  }
  return DEFAULT_POSITION;
};

const MiniChatWidget = () => {
  const [isOpen, setIsOpen] = useState(false);
  const [isExpanded, setIsExpanded] = useState(false);
  const [messages, setMessages] = useState(INITIAL_MESSAGES);
  const [inputValue, setInputValue] = useState("");
  const [isTyping, setIsTyping] = useState(false);
  const [suggestions, setSuggestions] = useState([
    "Tóm tắt ticket đang mở",
    "Dịch vụ nào đang lỗi?",
    "Kiểm tra trạng thái kết nối",
    "Có cảnh báo nào mới không?",
  ]);
  const [position, setPosition] = useState(readStoredPosition);
  const dragRef = useRef({ isDragging: false, startX: 0, startY: 0, moved: false });
  const suppressOpenRef = useRef(false);
  const messagesEndRef = useRef(null);
  const inputRef = useRef(null);
  const nextMessageId = useRef(2);
  const speech = useSpeechRecognition({
    onTranscript: ({ transcript }) => setInputValue(transcript),
  });

  const getNextMessageId = () => {
    nextMessageId.current += 1;
    return nextMessageId.current;
  };

  useEffect(() => {
    if (typeof window === "undefined") return;
    window.localStorage.setItem(POSITION_STORAGE_KEY, JSON.stringify(position));
  }, [position]);

  useEffect(() => {
    if (isOpen) {
      messagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
      setTimeout(() => inputRef.current?.focus(), 100);
      chatGatewayApi.quickReplies("admin")
        .then((items) => {
          if (Array.isArray(items) && items.length) {
            setSuggestions(items.map((item) => item.text || item.label || item).filter(Boolean).slice(0, 6));
          }
        })
        .catch(() => null);
    }
  }, [messages, isTyping, isOpen]);

  const askBackend = async (text) => {
    const trimmedText = String(text || "").trim();
    if (!trimmedText) return;

    setSuggestions([]);
    setMessages((prev) => [...prev, { id: getNextMessageId(), sender: "user", text: trimmedText, timestamp: nowLabel() }]);
    setInputValue("");
    setIsTyping(true);

    try {
      const response = await chatGatewayApi.sendMessage({ message: trimmedText, audience: "admin" });
      setMessages((prev) => [...prev, {
        id: getNextMessageId(),
        sender: "bot",
        text: response?.reply || response?.message || "Đã tiếp nhận yêu cầu hỗ trợ quản trị.",
        timestamp: nowLabel(),
      }]);
      if (Array.isArray(response?.quickReplies) && response.quickReplies.length) {
        setSuggestions(response.quickReplies.map((item) => item.text || item.label || item).filter(Boolean).slice(0, 6));
      }
    } catch (error) {
      setMessages((prev) => [...prev, {
        id: getNextMessageId(),
        sender: "bot",
        text: error.message || "Chưa kết nối được trợ lý quản trị.",
        timestamp: nowLabel(),
      }]);
    } finally {
      setIsTyping(false);
    }
  };

  const handleSubmit = (event) => {
    event.preventDefault();
    askBackend(inputValue);
  };

  const handleKeyDown = (event) => {
    if (event.key === "Enter" && !event.shiftKey) {
      event.preventDefault();
      askBackend(inputValue);
    }
  };

  const handleMouseMove = (event) => {
    if (!dragRef.current.isDragging || isExpanded) return;

    const nextX = event.clientX - dragRef.current.startX;
    const nextY = event.clientY - dragRef.current.startY;

    if (Math.abs(nextX - position.x) > 2 || Math.abs(nextY - position.y) > 2) {
      dragRef.current.moved = true;
    }

    setPosition({ x: nextX, y: nextY });
  };

  const handleMouseUp = () => {
    if (dragRef.current.moved) {
      suppressOpenRef.current = true;
      window.setTimeout(() => {
        suppressOpenRef.current = false;
      }, 120);
    }

    dragRef.current.isDragging = false;
    dragRef.current.moved = false;
    document.removeEventListener("mousemove", handleMouseMove);
    document.removeEventListener("mouseup", handleMouseUp);
  };

  const handleDragStart = (event) => {
    if (isExpanded) return;
    dragRef.current.isDragging = true;
    dragRef.current.moved = false;
    dragRef.current.startX = event.clientX - position.x;
    dragRef.current.startY = event.clientY - position.y;
    document.addEventListener("mousemove", handleMouseMove);
    document.addEventListener("mouseup", handleMouseUp);
  };

  const handleLauncherClick = () => {
    if (suppressOpenRef.current) return;
    setIsOpen(true);
  };

  return (
    <>
      {!isOpen && (
        <button
          className="mini-chat-launcher"
          onMouseDown={handleDragStart}
          onClick={handleLauncherClick}
          style={{ transform: `translate(${position.x}px, ${position.y}px)` }}
          aria-label="Mở hộp thoại hỗ trợ"
          type="button"
        >
          <span className="mini-chat-launcher__icon">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <path d="M3 18v-6a9 9 0 0 1 18 0v6" />
              <path d="M21 19a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3zM3 19a2 2 0 0 0 2 2h1a2 2 0 0 0 2-2v-3a2 2 0 0 0-2-2H3z" />
            </svg>
          </span>
          <span className="mini-chat-launcher__label">Hỗ trợ quản trị</span>
        </button>
      )}

      {isOpen && (
        <div
          className={`mini-chat ${isExpanded ? "mini-chat--expanded" : ""}`}
          style={{ transform: isExpanded ? "none" : `translate(${position.x}px, ${position.y}px)` }}
        >
          <div className="mini-chat__header" onMouseDown={handleDragStart}>
            <div className="mini-chat__identity">
              <div className="mini-chat__avatar">
                <svg viewBox="0 0 24 24" fill="currentColor">
                  <path d="M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm0 3c1.66 0 3 1.34 3 3s-1.34 3-3 3-3-1.34-3-3 1.34-3 3-3zm0 14.2c-2.5 0-4.71-1.28-6-3.22.03-1.99 4-3.08 6-3.08 1.99 0 5.97 1.09 6 3.08-1.29 1.94-3.5 3.22-6 3.22z" />
                </svg>
              </div>
              <div className="mini-chat__meta">
                <div className="mini-chat__title">TDMU AI Chatbot</div>
                <div className="mini-chat__status">
                  <span className="mini-chat__status-dot"></span> Đang sẵn sàng hỗ trợ
                </div>
              </div>
            </div>
            <div className="mini-chat__header-actions">
              <button
                className="mini-chat__icon-btn"
                onClick={(event) => {
                  event.stopPropagation();
                  setIsExpanded((current) => !current);
                  setPosition(DEFAULT_POSITION);
                }}
                title={isExpanded ? "Thu nhỏ" : "Phóng to"}
                type="button"
              >
                {isExpanded ? (
                  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                    <polyline points="4 14 10 14 10 20" />
                    <polyline points="20 10 14 10 14 4" />
                    <line x1="14" y1="10" x2="21" y2="3" />
                    <line x1="3" y1="21" x2="10" y2="14" />
                  </svg>
                ) : (
                  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                    <polyline points="15 3 21 3 21 9" />
                    <polyline points="9 21 3 21 3 15" />
                    <line x1="21" y1="3" x2="14" y2="10" />
                    <line x1="3" y1="21" x2="10" y2="14" />
                  </svg>
                )}
              </button>
              <button
                className="mini-chat__icon-btn"
                onClick={(event) => {
                  event.stopPropagation();
                  setIsOpen(false);
                }}
                title="Đóng"
                type="button"
              >
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
                  <line x1="18" y1="6" x2="6" y2="18" />
                  <line x1="6" y1="6" x2="18" y2="18" />
                </svg>
              </button>
            </div>
          </div>

          <div className="mini-chat__body">
            <div className="mini-chat__messages">
              {messages.map((msg, index) => (
                <div key={msg.id} className={`mini-chat__message mini-chat__message--${msg.sender}`}>
                  {msg.sender === "bot" && (index === 0 || messages[index - 1].sender !== "bot") && (
                    <div className="mini-chat__message-avatar">
                      <svg viewBox="0 0 24 24" fill="currentColor">
                        <path d="M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm0 3c1.66 0 3 1.34 3 3s-1.34 3-3 3-3-1.34-3-3 1.34-3 3-3zm0 14.2c-2.5 0-4.71-1.28-6-3.22.03-1.99 4-3.08 6-3.08 1.99 0 5.97 1.09 6 3.08-1.29 1.94-3.5 3.22-6 3.22z" />
                      </svg>
                    </div>
                  )}
                  <div className="mini-chat__bubble">
                    {msg.text}
                    <div className="mini-chat__time">{msg.timestamp}</div>
                  </div>
                </div>
              ))}
              {isTyping && (
                <div className="mini-chat__message mini-chat__message--bot">
                  <div className="mini-chat__message-avatar">
                    <svg viewBox="0 0 24 24" fill="currentColor">
                      <path d="M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm0 3c1.66 0 3 1.34 3 3s-1.34 3-3 3-3-1.34-3-3 1.34-3 3-3zm0 14.2c-2.5 0-4.71-1.28-6-3.22.03-1.99 4-3.08 6-3.08 1.99 0 5.97 1.09 6 3.08-1.29 1.94-3.5 3.22-6 3.22z" />
                    </svg>
                  </div>
                  <div className="mini-chat__bubble mini-chat__typing">
                    <span className="mini-chat__typing-dot"></span>
                    <span className="mini-chat__typing-dot"></span>
                    <span className="mini-chat__typing-dot"></span>
                  </div>
                </div>
              )}
              <div ref={messagesEndRef} />
            </div>

            {suggestions.length > 0 && (
              <div className="mini-chat__suggestions">
                <div className="mini-chat__suggestion-list">
                  {suggestions.map((text, idx) => (
                    <button key={idx} className="mini-chat__suggestion" onClick={() => askBackend(text)} type="button">
                      {text}
                    </button>
                  ))}
                </div>
              </div>
            )}
          </div>

          <div className="mini-chat__input-area">
            <form className="mini-chat__input-wrap" onSubmit={handleSubmit}>
              <textarea
                ref={inputRef}
                className="mini-chat__input"
                placeholder="Nhập câu hỏi của bạn..."
                value={inputValue}
                onChange={(event) => setInputValue(event.target.value)}
                onKeyDown={handleKeyDown}
              />
              {speech.isSupported && (
                <button
                  className={`mini-chat__send ${speech.isListening ? "mini-chat__send--listening" : ""}`}
                  onClick={() => (speech.isListening ? speech.stop() : speech.start())}
                  type="button"
                  title={speech.isListening ? "Dừng ghi âm" : "Nhập bằng giọng nói"}
                >
                  <svg viewBox="0 0 24 24" fill="currentColor">
                    <path d="M12 14.75a3.75 3.75 0 003.75-3.75V6a3.75 3.75 0 10-7.5 0v5A3.75 3.75 0 0012 14.75z" />
                    <path d="M6.5 11a.75.75 0 011.5 0 4 4 0 008 0 .75.75 0 011.5 0 5.5 5.5 0 01-4.75 5.44V19h2.25a.75.75 0 010 1.5h-6a.75.75 0 010-1.5h2.25v-2.56A5.5 5.5 0 016.5 11z" />
                  </svg>
                </button>
              )}
              <button className="mini-chat__send" type="submit">
                <svg viewBox="0 0 24 24" fill="currentColor">
                  <path d="M3.4 20.4l17.45-7.48a1 1 0 000-1.84L3.4 3.6a1 1 0 00-1.36 1.16l2.03 6.52a1 1 0 00.95.7h7.34a1 1 0 110 2H5.02a1 1 0 00-.95.7l-2.03 6.52A1 1 0 003.4 20.4z" />
                </svg>
              </button>
            </form>
          </div>
        </div>
      )}
    </>
  );
};

export default MiniChatWidget;
