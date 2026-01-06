using Microsoft.EntityFrameworkCore;

namespace WEBSITE_QLVLXD.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<DuAn> DuAns { get; set; }
        public DbSet<DanhMucDuAn> DanhMucDuAns { get; set; }
        public DbSet<DanhMucSanPham> DanhMucSanPhams { get; set; }
        public DbSet<SanPham> SanPhams { get; set; }
        public DbSet<NuocSanXuat> NuocSanXuats { get; set; }
        public DbSet<ThuongHieu> ThuongHieus { get; set; }
        public DbSet<DonHang> DonHangs { get; set; }
        public DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure User entity
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("User");
                entity.HasKey(e => e.Ma);
                
                // Cấu hình các thuộc tính
                entity.Property(e => e.Ma).HasMaxLength(10).IsRequired();
                entity.Property(e => e.HoTen).HasMaxLength(50);
                entity.Property(e => e.Email).HasMaxLength(50);
                entity.Property(e => e.DiaChi).HasMaxLength(100);
                entity.Property(e => e.TenDangNhap).HasMaxLength(20);
                entity.Property(e => e.MatKhau).HasMaxLength(50);
                entity.Property(e => e.Quyen).HasMaxLength(20);
                entity.Property(e => e.SDT).HasColumnType("numeric(10,0)");
            });

            // Configure DanhMucDuAn entity
            modelBuilder.Entity<DanhMucDuAn>(entity =>
            {
                entity.ToTable("DanhMucDuAn"); // Chỉ định tên bảng rõ ràng
                entity.HasKey(e => e.MaDMDA);
                entity.Property(e => e.MaDMDA).HasMaxLength(20).IsRequired();
                entity.Property(e => e.TenDMDA).HasMaxLength(255).IsRequired();
            });

            // Configure DanhMucSanPham entity
            modelBuilder.Entity<DanhMucSanPham>(entity =>
            {
                entity.ToTable("DanhMucSanPham"); // Chỉ định tên bảng rõ ràng
                entity.HasKey(e => e.MaDM);
                entity.Property(e => e.MaDM).HasMaxLength(20).IsRequired();
                entity.Property(e => e.TenDM).HasMaxLength(255).IsRequired();
            });

            // Configure DuAn entity
            modelBuilder.Entity<DuAn>(entity =>
            {
                entity.ToTable("DuAn"); // Chỉ định tên bảng rõ ràng
                entity.HasKey(e => e.MaDA);
                
                entity.HasOne(d => d.User)
                    .WithMany(p => p.DuAns)
                    .HasForeignKey(d => d.Ma)
                    .OnDelete(DeleteBehavior.ClientSetNull);
                    
                entity.HasOne(d => d.DanhMucDuAn)
                    .WithMany(p => p.DuAns)
                    .HasForeignKey(d => d.MaDMDA)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Configure DonHang entity
            modelBuilder.Entity<DonHang>(entity =>
            {
                entity.ToTable("DonHang"); // Chỉ định tên bảng rõ ràng
                entity.HasKey(e => e.MaDH);
                
                entity.HasOne(d => d.DuAn)
                    .WithMany(p => p.DonHangs)
                    .HasForeignKey(d => d.MaDA)
                    .OnDelete(DeleteBehavior.ClientSetNull);
            });

            // Configure SanPham entity
            modelBuilder.Entity<SanPham>(entity =>
            {
                entity.ToTable("SanPham");
                entity.HasKey(e => e.MaSP);
                
                // Explicit column mapping
                entity.Property(e => e.MaSP).HasColumnName("MaSP").HasMaxLength(20).IsRequired();
                entity.Property(e => e.TenSP).HasColumnName("TenSP").HasMaxLength(100);
                entity.Property(e => e.MaDM).HasColumnName("MaDM").HasMaxLength(20);
                entity.Property(e => e.MaTH).HasColumnName("MaTH").HasMaxLength(20);
                entity.Property(e => e.MaNuocSX).HasColumnName("MaNuocSX").HasMaxLength(20);
                entity.Property(e => e.MoTaSP).HasColumnName("MoTaSP").HasMaxLength(2000);
                entity.Property(e => e.DonViTinh).HasColumnName("DonViTinh").HasMaxLength(20);
                entity.Property(e => e.GiaNhap).HasColumnName("GiaNhap");
                entity.Property(e => e.GiaXuat).HasColumnName("GiaXuat");
                entity.Property(e => e.NgayNhap).HasColumnName("NgayNhap");
                entity.Property(e => e.NgayXuat).HasColumnName("NgayXuat");
                entity.Property(e => e.SoLuongTon).HasColumnName("SoLuongTon");
                entity.Property(e => e.HinhAnh).HasColumnName("HinhAnh").HasMaxLength(100);
                
                entity.HasOne(d => d.DanhMucSanPham)
                    .WithMany(p => p.SanPhams)
                    .HasForeignKey(d => d.MaDM)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                entity.HasOne(d => d.NuocSanXuat)
                    .WithMany(p => p.SanPhams)
                    .HasForeignKey(d => d.MaNuocSX)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                entity.HasOne(d => d.ThuongHieu)
                    .WithMany(p => p.SanPhams)
                    .HasForeignKey(d => d.MaTH)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure NuocSanXuat entity
            modelBuilder.Entity<NuocSanXuat>(entity =>
            {
                entity.ToTable("NuocSanXuat");
                entity.HasKey(e => e.MaNuocSX);
            });

            // Configure ThuongHieu entity
            modelBuilder.Entity<ThuongHieu>(entity =>
            {
                entity.ToTable("ThuongHieu");
                entity.HasKey(e => e.MaTH);
            });

            // Configure ChiTietDonHang entity
            modelBuilder.Entity<ChiTietDonHang>(entity =>
            {
                entity.ToTable("ChiTietDonHang"); // Chỉ định tên bảng rõ ràng
                entity.HasKey(e => e.MaCTDH); // Sử dụng MaCTDH làm primary key
                
                entity.HasOne(d => d.DonHang)
                    .WithMany(p => p.ChiTietDonHangs)
                    .HasForeignKey(d => d.MaDH)
                    .OnDelete(DeleteBehavior.ClientSetNull);
                    
                entity.HasOne(d => d.SanPham)
                    .WithMany()
                    .HasForeignKey(d => d.MaSP)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}

