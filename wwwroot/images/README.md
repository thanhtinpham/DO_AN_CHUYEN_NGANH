# Hướng dẫn sử dụng thư mục Images

## Cấu trúc thư mục:

```
wwwroot/images/
├── products/                    # Hình ảnh sản phẩm
│   ├── gach-op-lat/            # Gạch ốp lát
│   ├── san-vinyl/              # Sàn vinyl
│   ├── vat-lieu-mat-dung/      # Vật liệu mặt dựng
│   ├── vat-lieu-op-tran/       # Vật liệu ốp trần
│   ├── vat-lieu-op-tuong/      # Vật liệu ốp tường
│   ├── sat/                    # Sắt
│   └── thiet-bi-ve-sinh/       # Thiết bị vệ sinh
├── projects/                   # Hình ảnh dự án
│   ├── van-phong/              # Văn phòng
│   ├── truong-hoc/             # Trường học
│   ├── khach-san/              # Khách sạn
│   ├── cong-ty/                # Công ty
│   ├── nha-o/                  # Nhà ở
│   └── sua-chua-nho/           # Sửa chữa nhỏ
└── users/                      # Avatar người dùng
```

## Quy tắc đặt tên file:

### Sản phẩm:
- Format: `{MaSP}_{index}.{extension}`
- Ví dụ: `SP001_1.jpg`, `SP001_2.png`, `SP002_1.webp`

### Dự án:
- Format: `{MaDA}_{index}.{extension}`
- Ví dụ: `DA001_1.jpg`, `DA001_2.png`

### Users:
- Format: `{MaUser}_avatar.{extension}`
- Ví dụ: `U123456_avatar.jpg`

## Định dạng file được hỗ trợ:
- `.jpg`, `.jpeg` - Chất lượng tốt, dung lượng vừa phải
- `.png` - Hỗ trợ trong suốt, dung lượng lớn
- `.webp` - Chất lượng cao, dung lượng nhỏ (khuyến nghị)

## Kích thước khuyến nghị:
- **Sản phẩm**: 800x600px hoặc 1200x900px
- **Dự án**: 1200x800px hoặc 1920x1080px  
- **Avatar**: 200x200px (vuông)

## Trong Database:
- Lưu đường dẫn tương đối: `/images/products/gach-op-lat/SP001_1.jpg`
- Không lưu đường dẫn tuyệt đối