import Navbar from "../../components/user/Home/NavBar";
import MapDirectionHeroSection from "../../components/user/MapDirection/MapDirectionHeroSectionConnected";
import MiniChatWidget from "../../components/MiniChat/MiniChatWidget";
import FeaturedLocationsSection from "../../components/user/MapDirection/FeaturedLocationsSection";
import MapFooterSection from "../../components/user/MapDirection/MapFooterSection";

function MapDirection() {
    return (
        <>
            <Navbar />
            <MapDirectionHeroSection />
            <MiniChatWidget />
            <FeaturedLocationsSection />
            <MapFooterSection />
        </>
        
    )
}
export default MapDirection;
