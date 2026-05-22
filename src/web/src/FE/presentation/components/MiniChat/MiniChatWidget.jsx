import React, { useEffect, useRef, useState } from "react";
import { useNavigate } from "react-router-dom";
import { chatbotApi } from "../../../../services/api";
import useSpeechRecognition from "../../../../hooks/useSpeechRecognition";
import "./MiniChatWidget.css";

const nowLabel = () => new Date().toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });

const DEFAULT_QUICK_REPLIES = [
  "Lich thi hoc ky 2",
  "Dong hoc phi qua App",
  "Thu tuc bao luu",
];

const MiniChatWidget = ({
  title = "TDMU AI Chatbot",
  initialMessage = "Chao ban! Toi la tro ly ao cua TDMU. Toi co the giup gi cho ban hom nay?",
  quickReplies: quickRepliesProp,
  contextPrompt = "",
}) => {
  const navigate = useNavigate();
  const [isOpen, setIsOpen] = useState(false);
  const [inputValue, setInputValue] = useState("");
  const [messages, setMessages] = useState([
    { id: 1, sender: "assistant", text: initialMessage, timestamp: nowLabel() },
  ]);
  const [quickReplies] = useState(quickRepliesProp?.length ? quickRepliesProp : DEFAULT_QUICK_REPLIES);
  const [isTyping, setIsTyping] = useState(false);
  const [pendingNavigationTarget, setPendingNavigationTarget] = useState(null);
  const messagesEndRef = useRef(null);
  const nextMessageId = useRef(1);
  const speech = useSpeechRecognition({
    onTranscript: ({ transcript }) => setInputValue(transcript),
  });

  const getNextMessageId = () => {
    nextMessageId.current += 1;
    return nextMessageId.current;
  };

  useEffect(() => {
    if (messagesEndRef.current) {
      messagesEndRef.current.scrollIntoView({ behavior: "smooth" });
    }
  }, [messages, isOpen, isTyping]);

  const askBackend = async (text) => {
    const trimmed = String(text || "").trim();
    if (!trimmed) return;

    const userMessage = { id: getNextMessageId(), sender: "user", text: trimmed, timestamp: nowLabel() };
    setMessages((prev) => [...prev, userMessage]);
    setInputValue("");
    setIsTyping(true);

    try {
      const response = await chatbotApi.query(
        contextPrompt ? `${trimmed}\n\nNgu canh: ${contextPrompt}` : trimmed,
      );
      setPendingNavigationTarget(response.navigationTarget || null);
      setMessages((prev) => [
        ...prev,
        {
          id: getNextMessageId(),
          sender: "assistant",
          text: response.reply,
          timestamp: nowLabel(),
          navigationTarget: response.navigationTarget || null,
        },
      ]);
    } catch (error) {
      setMessages((prev) => [
        ...prev,
        {
          id: getNextMessageId(),
          sender: "assistant",
          text: error.message || "Xin loi, hien tai chatbot chua phan hoi duoc. Ban vui long thu lai sau.",
          timestamp: nowLabel(),
        },
      ]);
    } finally {
      setIsTyping(false);
    }
  };

  const handleSend = () => askBackend(inputValue);
  const handleQuickReply = (text) => askBackend(text);
  const confirmNavigation = () => {
    if (!pendingNavigationTarget?.nodeId) return;
    const end = encodeURIComponent(pendingNavigationTarget.nodeId);
    setPendingNavigationTarget(null);
    setIsOpen(false);
    navigate(`/ban-do-tim-duong?end=${end}`);
  };

  const dismissNavigation = () => {
    setPendingNavigationTarget(null);
    setMessages((prev) => [
      ...prev,
      { id: getNextMessageId(), sender: "assistant", text: "Đã giữ nguyên màn hình hiện tại. Khi cần tìm đường, bạn có thể hỏi lại tên phòng hoặc địa điểm.", timestamp: nowLabel() },
    ]);
  };
  const handleKeyDown = (event) => {
    if (event.key === "Enter") {
      event.preventDefault();
      handleSend();
    }
  };

  return (
    <div className={`mini-chat-widget ${isOpen ? "mini-chat-widget--open" : ""}`}>
      <div className="mini-chat-widget__panel">
        <div className="mini-chat-widget__header">
          <div className="mini-chat-widget__identity">
            <div className="mini-chat-widget__avatar">
              <svg xmlns="http://www.w3.org/2000/svg" fill="currentColor" viewBox="0 0 24 24"><path d="M12 2a5 5 0 100 10 5 5 0 000-10zM20.59 22c0-3.87-3.13-7-7-7h-3.18c-3.87 0-7 3.13-7 7h17.18z" /></svg>
            </div>
            <div className="mini-chat-widget__meta">
              <div className="mini-chat-widget__title">{title}</div>
              <div className="mini-chat-widget__status"><span className="status-dot"></span> Đang sẵn sàng</div>
            </div>
          </div>
          <button className="mini-chat-widget__close" onClick={() => setIsOpen((current) => !current)} type="button">
            <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2.5} stroke="currentColor"><path strokeLinecap="round" strokeLinejoin="round" d="M6 18L18 6M6 6l12 12" /></svg>
          </button>
        </div>

        <div className="mini-chat-widget__body">
          {messages.map((msg) => (
            <div key={msg.id} className={`mini-chat-widget__message mini-chat-widget__message--${msg.sender}`}>
              <div className="mini-chat-widget__bubble">
                {msg.text}
                {msg.timestamp && <div className="mini-chat__time">{msg.timestamp}</div>}
              </div>
            </div>
          ))}
          {isTyping && (
            <div className="mini-chat-widget__message mini-chat-widget__message--assistant">
              <div className="mini-chat-widget__bubble">Đang xử lý câu hỏi...</div>
            </div>
          )}

          <div className="mini-chat-widget__quick-replies-wrap">
            {pendingNavigationTarget && (
              <div className="mini-chat-widget__route-confirm">
                <div className="mini-chat-widget__route-title">Tìm đường đến {pendingNavigationTarget.name}?</div>
                <div className="mini-chat-widget__route-actions">
                  <button type="button" className="mini-chat-widget__route-btn mini-chat-widget__route-btn--yes" onClick={confirmNavigation}>Yes</button>
                  <button type="button" className="mini-chat-widget__route-btn" onClick={dismissNavigation}>No</button>
                </div>
              </div>
            )}
            <div className="mini-chat-widget__quick-label">Goi y cau hoi:</div>
            <div className="mini-chat-widget__quick-replies">
              {quickReplies.map((reply, idx) => (
                <button key={idx} className="mini-chat-widget__quick-btn" onClick={() => handleQuickReply(reply)} type="button">{reply}</button>
              ))}
            </div>
          </div>

          <div ref={messagesEndRef} />
        </div>

        <div className="mini-chat-widget__footer">
          <input
            type="text"
            className="mini-chat-widget__input"
            placeholder="Nhap tin nhan..."
            value={inputValue}
            onChange={(event) => setInputValue(event.target.value)}
            onKeyDown={handleKeyDown}
          />
          {speech.isSupported && (
            <button
              className={`mini-chat-widget__send ${speech.isListening ? "mini-chat-widget__send--listening" : ""}`}
              onClick={() => (speech.isListening ? speech.stop() : speech.start())}
              type="button"
              title={speech.isListening ? "Dung ghi am" : "Nhap bang giong noi"}
            >
              <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor"><path d="M12 14.75a3.75 3.75 0 003.75-3.75V6a3.75 3.75 0 10-7.5 0v5A3.75 3.75 0 0012 14.75z" /><path d="M6.5 11a.75.75 0 011.5 0 4 4 0 008 0 .75.75 0 011.5 0 5.5 5.5 0 01-4.75 5.44V19h2.25a.75.75 0 010 1.5h-6a.75.75 0 010-1.5h2.25v-2.56A5.5 5.5 0 016.5 11z" /></svg>
            </button>
          )}
          <button className="mini-chat-widget__send" onClick={handleSend} type="button">
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor"><path d="M3.478 2.404a.75.75 0 00-.926.941l2.432 7.905H13.5a.75.75 0 010 1.5H4.984l-2.432 7.905a.75.75 0 00.926.94 60.519 60.519 0 0018.445-8.986.75.75 0 000-1.218A60.517 60.517 0 003.478 2.404z" /></svg>
          </button>
        </div>
      </div>

      <button className="mini-chat-widget__fab" onClick={() => setIsOpen((current) => !current)} type="button">
        <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth={2} stroke="currentColor"><path strokeLinecap="round" strokeLinejoin="round" d="M12 20.25c4.97 0 9-3.694 9-8.25s-4.03-8.25-9-8.25S3 7.444 3 12c0 2.104.859 4.023 2.273 5.48.432.447.74 1.04.586 1.641a4.483 4.483 0 01-.923 1.785A5.969 5.969 0 006 21c1.282 0 2.47-.402 3.445-1.087.81.22 1.668.337 2.555.337z" /></svg>
      </button>
    </div>
  );
};

export default MiniChatWidget;
