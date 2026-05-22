import Navbar from "../../components/user/Home/NavBar";
import HeroSection from "../../components/user/Home/HeroSection";
import SearchBox from "../../components/user/Home/SearchBox";
// import Searchbox from "../../components/user/Home/SearchBox";
import CoreFeatures from "../../components/user/Home/CoreFeatures";
import SmartDirectionCard from "../../components/user/Home/SmartDirectionCard";
import AssistantSection from "../../components/user/Home/FreshmanAssistantSection";
import FooterSection from "../../components/user/Home/FooterSection";
import MiniChatWidget from "../../components/MiniChat/MiniChatWidget";
function HomePage() {
    return (
        <>
            <Navbar />
            <HeroSection />
            {/* <SearchBox /> */}
            <CoreFeatures />
            <SmartDirectionCard />
            <AssistantSection />
            <FooterSection />
            <MiniChatWidget />
        </>
    );
}

export default HomePage;