import React, { useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { chatbotApi } from "../../../../../services/api";
import { APP_ROUTES, buildUrl } from "../../../../../utils/appRoutes";
import "./FreshmanAssistantSection.css";

const starterMessages = [
  {
    id: 1,
    sender: "assistant",
    text: "Chào bạn! Mình có thể hỗ trợ thủ tục nhập học, học phí, lịch học và đường đi trong trường.",
  },
];

const FreshmanAssistantSection = () => {
  const navigate = useNavigate();
  const [message, setMessage] = useState("");
  const [messages, setMessages] = useState(starterMessages);
  const [isTyping, setIsTyping] = useState(false);
  const nextIdRef = useRef(starterMessages.length + 1);

  const appendMessage = (sender, text, extra = {}) => {
    const messageId = nextIdRef.current;
    nextIdRef.current += 1;
    setMessages((prev) => [...prev, { id: messageId, sender, text, ...extra }]);
  };

  const sendMessage = async (value = message) => {
    const trimmed = String(value || "").trim();
    if (!trimmed) return;

    appendMessage("user", trimmed);
    setMessage("");
    setIsTyping(true);

    try {
      const response = await chatbotApi.query(trimmed);
      appendMessage("assistant", response.reply, {
        navigationTarget: response.navigationTarget || null,
      });
    } catch (error) {
      appendMessage("assistant", error.message || "Xin lỗi, chatbot đang tạm thời gián đoạn. Bạn thử lại sau giúp mình.");
    } finally {
      setIsTyping(false);
    }
  };

  return (
    <section className="freshman-assistant">
      <div className="freshman-assistant__container">
        <div className="freshman-assistant__grid">
          <div className="freshman-assistant__left">
            <h2 className="freshman-assistant__title">Dành cho Tân sinh viên</h2>

            <div className="freshman-assistant__list">
              <div className="freshman-card freshman-card--active">
                <div className="freshman-card__check">
                  <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 20 20" fill="currentColor">
                    <path fillRule="evenodd" d="M16.704 4.153a.75.75 0 01.143 1.052l-8 10.5a.75.75 0 01-1.127.075l-4.5-4.5a.75.75 0 011.06-1.06l3.894 3.893 7.48-9.817a.75.75 0 011.05-.143z" clipRule="evenodd" />
                  </svg>
                </div>
                <div className="freshman-card__content">
                  <h3 className="freshman-card__heading">Thủ tục nhập học</h3>
                  <p className="freshman-card__text">Hướng dẫn các bước nộp hồ sơ và xác nhận nhập học ngay trong khung chat.</p>
                </div>
              </div>

              <div className="freshman-card">
                <div className="freshman-card__check"></div>
                <div className="freshman-card__content">
                  <h3 className="freshman-card__heading">Giấy tờ cần thiết</h3>
                  <p className="freshman-card__text">Hỏi trực tiếp để lấy danh sách hồ sơ cần chuẩn bị theo từng trường hợp.</p>
                </div>
              </div>

              <div className="freshman-card">
                <div className="freshman-card__check"></div>
                <div className="freshman-card__content">
                  <h3 className="freshman-card__heading">Học phí và phòng học</h3>
                  <p className="freshman-card__text">Chatbot có thể trả lời học phí, lịch học và gợi ý đường đi đến phòng học.</p>
                </div>
              </div>
            </div>
          </div>

          <div className="assistant-chat__wrapper">
            <div className="assistant-chat">
              <div className="assistant-chat__header">
                <div className="assistant-chat__identity">
                  <div className="assistant-chat__avatar">
                    <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor">
                      <path d="M12 2a5 5 0 100 10 5 5 0 000-10zM20.59 22c0-3.87-3.13-7-7-7h-3.18c-3.87 0-7 3.13-7 7h17.18z" />
                    </svg>
                  </div>
                  <div className="assistant-chat__meta">
                    <span className="assistant-chat__name">TDMU AI Assistant</span>
                    <span className="assistant-chat__status">
                      <span className="status-dot"></span> Đang hoạt động
                    </span>
                  </div>
                </div>
                <button
                  className="assistant-chat__settings"
                  type="button"
                  onClick={() => navigate(buildUrl(APP_ROUTES.map, { end: "E1.201" }))}
                >
                  <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
                    <path strokeLinecap="round" strokeLinejoin="round" d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
                  </svg>
                </button>
              </div>

              <div className="assistant-chat__body">
                {messages.map((item) => (
                  <div
                    key={item.id}
                    className={`assistant-chat__message-row assistant-chat__message-row--${item.sender}`}
                  >
                    <div className={`assistant-chat__msg-avatar ${item.sender === "assistant" ? "assistant-bg" : "user-bg"}`}>
                      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor">
                        <path d={item.sender === "assistant"
                          ? "M12 2a5 5 0 100 10 5 5 0 000-10zM20.59 22c0-3.87-3.13-7-7-7h-3.18c-3.87 0-7 3.13-7 7h17.18z"
                          : "M12 12a5 5 0 100-10 5 5 0 000 10zm0 2c-5.33 0-8 2.67-8 8h16c0-5.33-2.67-8-8-8z"}
                        />
                      </svg>
                    </div>
                    <div className={`assistant-chat__bubble assistant-chat__bubble--${item.sender}`}>
                      {item.text}
                      {item.sender === "assistant" && item.navigationTarget?.nodeId && (
                        <button
                          className="assistant-chat__bubble-action"
                          type="button"
                          onClick={() => navigate(buildUrl(APP_ROUTES.map, { end: item.navigationTarget.nodeId }))}
                        >
                          Xem đường đi
                        </button>
                      )}
                    </div>
                  </div>
                ))}
                {isTyping && (
                  <div className="assistant-chat__message-row assistant-chat__message-row--assistant">
                    <div className="assistant-chat__msg-avatar assistant-bg">
                      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor"><path d="M12 2a5 5 0 100 10 5 5 0 000-10zM20.59 22c0-3.87-3.13-7-7-7h-3.18c-3.87 0-7 3.13-7 7h17.18z" /></svg>
                    </div>
                    <div className="assistant-chat__bubble assistant-chat__bubble--assistant">
                      Đang trả lời...
                    </div>
                  </div>
                )}
              </div>

              <div className="assistant-chat__footer">
                <input
                  type="text"
                  className="assistant-chat__input"
                  placeholder="Nhập câu hỏi của bạn..."
                  value={message}
                  onChange={(event) => setMessage(event.target.value)}
                  onKeyDown={(event) => {
                    if (event.key === "Enter") {
                      event.preventDefault();
                      sendMessage();
                    }
                  }}
                />
                <button className="assistant-chat__send" type="button" onClick={() => sendMessage()}>
                  <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor">
                    <path d="M3.478 2.404a.75.75 0 00-.926.941l2.432 7.905H13.5a.75.75 0 010 1.5H4.984l-2.432 7.905a.75.75 0 00.926.94 60.519 60.519 0 0018.445-8.986.75.75 0 000-1.218A60.517 60.517 0 003.478 2.404z" />
                  </svg>
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
};

export default FreshmanAssistantSection;
