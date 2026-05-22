import Navbar from "../../components/user/Home/NavBar";
import HeroSectionAbout from "../../components/user/About/HeroSectionAbout";
import MissionVisionAbout from "../../components/user/About/MissionVisionAbout";
import SupportRoles from "../../components/user/About/SupportRolesSection";
import CoreCapabilitiesSection from "../../components/user/About/CoreCapabilitiesSection";
import WhyUseSection from "../../components/user/About/WhyUseSection";
import ExperienceJourneySection from "../../components/user/About/ExperienceJourneySection";
import SmartNavigationSection from "../../components/user/About/SmartNavigationSection";
import FreshmanCornerSection from "../../components/user/About/FreshmanCornerSection";
import InteractiveDemoSection from "../../components/user/About/InteractiveDemoSection";
import AboutFooterSection from "../../components/user/About/AboutFooterSection";
import MiniChatWidget from "../../components/MiniChat/MiniChatWidget";

function AboutPage() {
    return (
        <>
            <Navbar />
            <HeroSectionAbout />
            <MissionVisionAbout />
            <SupportRoles />
            <CoreCapabilitiesSection />
            <WhyUseSection />
            <ExperienceJourneySection />
            <SmartNavigationSection />
            <FreshmanCornerSection />
            <InteractiveDemoSection />
            <AboutFooterSection />
            <MiniChatWidget />
        </>

    )
}
export default AboutPage;