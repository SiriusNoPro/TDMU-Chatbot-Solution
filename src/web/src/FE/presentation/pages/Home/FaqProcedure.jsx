import { useEffect } from 'react';
import Navbar from '../../components/user/Home/NavBar';
import FaqHeroSection from '../../components/user/FAQ Procedure/FaqHeroSection';
import FaqContentSection from '../../components/user/FAQ Procedure/FaqContentSectionConnected';
import FreshmanInfoSection from '../../components/user/FAQ Procedure/FreshmanInfoSection';
import MiniChatWidget from '../../components/MiniChat/MiniChatWidget';
import FooterSection from '../../components/user/FAQ Procedure/FooterSection';

function FaqProcedure() {
  useEffect(() => {
    if (!window.location.hash) return;
    const id = window.location.hash.replace('#', '');
    requestAnimationFrame(() => {
      document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
    });
  }, []);

  return (
    <>
      <Navbar />
      <FaqHeroSection />
      <FaqContentSection />
      <FreshmanInfoSection />
      <FooterSection />
      <MiniChatWidget />
    </>
  );
}

export default FaqProcedure;
