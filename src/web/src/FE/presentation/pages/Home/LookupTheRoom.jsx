import Navbar from "../../components/user/Home/NavBar";
import RoomLookupHeroSection from "../../components/user/LookupTheRoom/RoomLookupHeroSection";
import RoomLookupResultsSection from "../../components/user/LookupTheRoom/RoomLookupResultsSectionConnected";
import MiniChatWidget from "../../components/MiniChat/MiniChatWidget";
import RoomLookupFooterSection from "../../components/user/LookupTheRoom/RoomLookupFooterSection";

function LookupTheRoom() {
  return (
    <>
      <Navbar />
      <RoomLookupHeroSection />
      <RoomLookupResultsSection />
      <MiniChatWidget
        title="Chatbot tra cuu phong"
        initialMessage="Toi co the ho tro tim phong hoc, giai thich lich hoc ca nhan va goi y cach di den phong dang co lop."
        quickReplies={[
          "Hom nay toi hoc phong nao?",
          "Chỉ đường đến phòng học đang xanh",
          "Vi sao chi co toi da 2 phong duoc danh dau?",
        ]}
        contextPrompt="Nguoi dung dang o trang tra cuu phong hoc ca nhan hoa. Hay uu tien cau tra loi ve lich hoc, phong hoc, va chi duong trong khuon vien."
      />
      <RoomLookupFooterSection />
    </>
  );
}

export default LookupTheRoom;
