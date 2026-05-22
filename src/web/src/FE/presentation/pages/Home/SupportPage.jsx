import Navbar      from "../../components/user/Home/NavBar";
import MiniChatWidget from "../../components/MiniChat/MiniChatWidget";
import HeroSection from "../../components/user/Support/HeroSection";
import SupportSection from "../../components/user/Support/SupportSectionConnected";
import FooterSection from "../../components/user/LookupTheRoom/RoomLookupFooterSection"; //FooterSection";
function SupportPage() {
    return (
        <>
            <Navbar />
            <HeroSection />
            <MiniChatWidget />
            <SupportSection />
            <FooterSection />
        </>
    )
}
export default SupportPage;
