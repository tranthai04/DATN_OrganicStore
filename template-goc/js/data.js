/* Dữ liệu mẫu: sản phẩm, danh mục, bài viết. Sau này thay bằng API/CSDL thật. */
window.CATEGORIES = [
  { id: "rau-cu-qua", name: "Rau củ quả", img: "images/category-thumb-1.jpg" },
  { id: "sua-trung", name: "Sữa & trứng", img: "images/category-thumb-2.jpg" },
  { id: "thit", name: "Thịt sạch", img: "images/category-thumb-5.jpg" },
  { id: "hai-san", name: "Hải sản", img: "images/category-thumb-3.jpg" },
  { id: "banh-mi", name: "Bánh mì & bánh ngọt", img: "images/category-thumb-6.jpg" },
  { id: "ngu-coc", name: "Ngũ cốc & mì", img: "images/category-thumb-7.jpg" },
  { id: "do-uong", name: "Đồ uống", img: "images/category-thumb-4.jpg" },
  { id: "an-vat", name: "Đồ ăn vặt", img: "images/category-thumb-8.jpg" }
];

window.PRODUCTS = [
  { id: 1, name: "Bánh mì nguyên cám", cat: "banh-mi", price: 45000, old: 50000, img: "images/product-thumb-1.png", rating: 4.5, reviews: 222, unit: "gói 400g", best: true, desc: "Bánh mì nguyên cám nướng mỗi sáng, giàu chất xơ, không chất bảo quản." },
  { id: 2, name: "Yến mạch nguyên hạt", cat: "ngu-coc", price: 89000, old: 99000, img: "images/product-thumb-2.png", rating: 4.5, reviews: 41, unit: "hộp 500g", best: true, desc: "Yến mạch hữu cơ nguyên hạt, thích hợp cho bữa sáng lành mạnh." },
  { id: 3, name: "Phô mai Cheddar nguyên khối", cat: "sua-trung", price: 135000, old: 150000, img: "images/product-thumb-3.png", rating: 4.5, reviews: 32, unit: "khối 250g", best: true, desc: "Phô mai Cheddar vị đậm, làm từ sữa tươi nguyên chất." },
  { id: 4, name: "Rau bina baby hữu cơ", cat: "rau-cu-qua", price: 39000, old: 45000, img: "images/product-thumb-4.png", rating: 4.5, reviews: 222, unit: "gói 200g", best: true, desc: "Rau bina baby trồng hữu cơ, thu hoạch trong ngày." },
  { id: 5, name: "Rau chân vịt tươi", cat: "rau-cu-qua", price: 35000, old: 40000, img: "images/product-thumb-5.png", rating: 4, reviews: 120, unit: "bó 300g", best: true, desc: "Rau chân vịt tươi xanh từ nông trại Đà Lạt, không thuốc trừ sâu." },
  { id: 6, name: "Cá hồi tươi", cat: "hai-san", price: 289000, old: 320000, img: "images/product-thumb-6.png", rating: 5, reviews: 98, unit: "khay 300g", best: true, desc: "Cá hồi phi lê tươi, giàu Omega-3, bảo quản lạnh nghiêm ngặt." },
  { id: 7, name: "Mì Spaghetti nhập khẩu Ý", cat: "ngu-coc", price: 62000, old: 70000, img: "images/product-thumb-7.png", rating: 4.5, reviews: 76, unit: "gói 500g", best: true, desc: "Mì Spaghetti lúa mì durum nhập khẩu trực tiếp từ Ý." },
  { id: 8, name: "Táo xanh Granny Smith", cat: "rau-cu-qua", price: 95000, old: 110000, img: "images/product-thumb-8.png", rating: 4.5, reviews: 65, unit: "kg", best: true, desc: "Táo xanh giòn, vị chua nhẹ, nhập khẩu tươi mỗi tuần." },
  { id: 9, name: "Sữa tươi hữu cơ ít béo 2%", cat: "sua-trung", price: 48000, old: 55000, img: "images/product-thumb-9.png", rating: 4.5, reviews: 210, unit: "hộp 1 lít", best: true, desc: "Sữa tươi hữu cơ thanh trùng, không đường, không chất bảo quản." },
  { id: 10, name: "Sữa chua Hy Lạp không đường", cat: "sua-trung", price: 59000, old: 65000, img: "images/product-thumb-10.png", rating: 4.5, reviews: 134, unit: "hũ 500g", best: true, desc: "Sữa chua Hy Lạp đặc mịn, nhiều protein, tốt cho tiêu hóa." },
  { id: 11, name: "Nước cam ép nguyên chất", cat: "do-uong", price: 52000, old: 60000, img: "images/product-thumb-11.png", rating: 4.5, reviews: 88, unit: "chai 1 lít", desc: "Nước cam ép 100%, không bã, không đường thêm." },
  { id: 12, name: "Cam tươi", cat: "rau-cu-qua", price: 55000, old: 62000, img: "images/product-thumb-12.png", rating: 4.5, reviews: 150, unit: "kg", desc: "Cam sành mọng nước, giàu vitamin C, trồng theo tiêu chuẩn VietGAP." },
  { id: 13, name: "Socola đen thủ công", cat: "an-vat", price: 79000, old: 90000, img: "images/product-thumb-13.png", rating: 4.5, reviews: 57, unit: "thanh 100g", desc: "Socola đen 70% cacao, làm thủ công từ hạt cacao hữu cơ." },
  { id: 14, name: "Cần tây xanh", cat: "rau-cu-qua", price: 32000, old: 38000, img: "images/product-thumb-14.png", rating: 4, reviews: 44, unit: "bó 500g", desc: "Cần tây giòn ngọt, thích hợp làm salad, nước ép detox." },
  { id: 15, name: "Bánh mì sandwich", cat: "banh-mi", price: 32000, old: 36000, img: "images/product-thumb-15.png", rating: 4.5, reviews: 190, unit: "gói 350g", desc: "Bánh mì sandwich mềm thơm, làm từ bột mì hữu cơ." },
  { id: 16, name: "Táo Honeycrisp", cat: "rau-cu-qua", price: 129000, old: 145000, img: "images/product-thumb-16.png", rating: 5, reviews: 72, unit: "kg", desc: "Táo Honeycrisp giòn ngọt, nhập khẩu từ Mỹ." },
  { id: 17, name: "Bánh mì ngũ cốc", cat: "banh-mi", price: 52000, old: 58000, img: "images/product-thumb-17.png", rating: 4.5, reviews: 63, unit: "ổ 450g", desc: "Bánh mì ngũ cốc nhiều hạt, thích hợp cho người ăn kiêng." },
  { id: 19, name: "Nước ép dưa lưới Sunstar", cat: "do-uong", price: 45000, old: 50000, img: "images/product-thumb-19.png", rating: 4.5, reviews: 39, unit: "chai 500ml", desc: "Nước ép dưa lưới tươi mát, không chất bảo quản." },
  { id: 22, name: "Socola đen nguyên chất", cat: "an-vat", price: 99000, old: 110000, img: "images/product-thumb-22.png", rating: 4.5, reviews: 48, unit: "hộp 150g", desc: "Socola đen nguyên chất cao cấp, hậu vị thanh." },
  { id: 20, name: "Nước ép dưa lưới tươi", cat: "do-uong", price: 48000, old: 54000, img: "images/product-thumb-20.png", rating: 4, reviews: 28, unit: "chai 500ml", desc: "Nước ép dưa lưới ép lạnh, giữ trọn vị ngọt tự nhiên." }
];

window.POSTS = [
  {
    id: 1, title: "5 mẹo chọn rau củ sạch tươi ngon cho gia đình", date: "22/08/2026", cat: "Mẹo hay", img: "images/post-thumbnail-1.jpg",
    excerpt: "Làm sao để phân biệt rau củ sạch và rau củ phun thuốc? Cùng tìm hiểu những mẹo đơn giản khi đi chợ.",
    content: ["Rau củ sạch thường có màu sắc tự nhiên, không quá bóng bẩy hay xanh đậm bất thường. Khi cầm lên, rau có độ tươi giòn và mùi thơm đặc trưng.", "Nên ưu tiên chọn rau theo mùa, có nguồn gốc rõ ràng, tem truy xuất và chứng nhận VietGAP hoặc hữu cơ.", "Sau khi mua về, hãy ngâm rau với nước muối loãng 10 phút, rửa lại dưới vòi nước chảy rồi bảo quản ngăn mát tủ lạnh.", "Tại Organic, mọi sản phẩm đều được kiểm định chất lượng và có thông tin nguồn gốc nông trại để bạn hoàn toàn yên tâm."]
  },
  {
    id: 2, title: "Thực đơn eat clean một tuần cho người bận rộn", date: "25/08/2026", cat: "Thực đơn", img: "images/post-thumbnail-2.jpg",
    excerpt: "Gợi ý thực đơn eat clean đơn giản, dễ nấu với nguyên liệu sạch dành cho dân văn phòng.",
    content: ["Eat clean không có nghĩa là kiêng khem quá mức. Điều quan trọng là chọn thực phẩm nguyên bản, ít chế biến.", "Bữa sáng: yến mạch với sữa chua Hy Lạp và trái cây. Bữa trưa: cá hồi áp chảo, salad rau bina. Bữa tối: ức gà luộc và rau củ hấp.", "Chuẩn bị nguyên liệu vào cuối tuần giúp bạn tiết kiệm thời gian nấu nướng trong những ngày bận rộn."]
  },
  {
    id: 3, title: "Vì sao nên chọn thực phẩm hữu cơ?", date: "28/08/2026", cat: "Kiến thức", img: "images/post-thumbnail-3.jpg",
    excerpt: "Thực phẩm hữu cơ khác gì so với thực phẩm thông thường? Lợi ích với sức khỏe và môi trường.",
    content: ["Thực phẩm hữu cơ được sản xuất không sử dụng thuốc trừ sâu hóa học, phân bón tổng hợp hay chất kích thích tăng trưởng.", "Việc tiêu thụ thực phẩm hữu cơ giúp giảm lượng tồn dư hóa chất trong cơ thể và góp phần bảo vệ đất, nguồn nước.", "Dù giá thành cao hơn một chút, đây là khoản đầu tư xứng đáng cho sức khỏe lâu dài của cả gia đình."]
  }
];

window.COUPONS = {
  ORGANIC25: { type: "percent", value: 25, label: "Giảm 25% cho đơn đầu tiên" },
  GIAM50K: { type: "fixed", value: 50000, label: "Giảm 50.000₫" },
  FREESHIP: { type: "ship", value: 0, label: "Miễn phí vận chuyển" }
};
