import { useEffect, useMemo, useRef, useState } from "react";

const getSpeechRecognition = () => {
  if (typeof window === "undefined") return null;
  return window.SpeechRecognition || window.webkitSpeechRecognition || null;
};

const joinTranscript = (base, transcript) => [base.trim(), transcript.trim()].filter(Boolean).join(" ").trim();

const useSpeechRecognition = ({ language = "vi-VN", onTranscript }) => {
  const recognitionRef = useRef(null);
  const onTranscriptRef = useRef(onTranscript);
  const [isSupported] = useState(() => Boolean(getSpeechRecognition()));
  const [isListening, setIsListening] = useState(false);

  useEffect(() => {
    onTranscriptRef.current = onTranscript;
  }, [onTranscript]);

  useEffect(() => {
    const Recognition = getSpeechRecognition();
    if (!Recognition) return undefined;

    const recognition = new Recognition();
    recognition.lang = language;
    recognition.interimResults = true;
    recognition.maxAlternatives = 1;
    recognition.continuous = false;

    recognition.onstart = () => setIsListening(true);
    recognition.onend = () => setIsListening(false);
    recognition.onerror = () => setIsListening(false);
    recognition.onresult = (event) => {
      let finalText = "";
      let interimText = "";

      for (let index = event.resultIndex; index < event.results.length; index += 1) {
        const result = event.results[index];
        const transcript = result[0]?.transcript || "";
        if (result.isFinal) {
          finalText += transcript;
        } else {
          interimText += transcript;
        }
      }

      onTranscriptRef.current?.({
        transcript: joinTranscript(finalText, interimText),
        isFinal: Boolean(finalText.trim()),
      });
    };

    recognitionRef.current = recognition;
    return () => {
      recognition.stop();
      recognitionRef.current = null;
    };
  }, [language]);

  const api = useMemo(() => ({
    isSupported,
    isListening,
    start: () => recognitionRef.current?.start(),
    stop: () => recognitionRef.current?.stop(),
  }), [isListening, isSupported]);

  return api;
};

export default useSpeechRecognition;
