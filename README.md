# Library Management Solution

[![.NET](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-Web_API-512BD4?logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core/)
[![SQL Server](https://img.shields.io/badge/SQL_Server-Database-CC2927?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![License](https://img.shields.io/badge/license-Not_specified-lightgrey)](https://github.com/truong-2005/LibraryManagement_Solution)

Hệ thống quản lý thư viện được xây dựng bằng ASP.NET Core Web API, Entity Framework Core và SQL Server. Dự án hỗ trợ quản lý tài khoản, độc giả, danh mục, sách, phiếu mượn/trả và báo cáo thống kê.

## Mục lục

- [Tính năng](#tính-năng)
- [Công nghệ](#công-nghệ)
- [Cài đặt](#cài-đặt)
- [Chạy ứng dụng](#chạy-ứng-dụng)
- [Sử dụng API](#sử-dụng-api)
- [Cấu trúc dự án](#cấu-trúc-dự-án)
- [Bảo mật](#bảo-mật)

## Tính năng

- Đăng nhập và phân quyền theo vai trò: `ADMIN`, `LIBRARIAN`, `READER`
- Quản lý người dùng và khóa/mở tài khoản
- Quản lý thông tin độc giả, thẻ độc giả
- Quản lý danh mục và sách
- Upload ảnh bìa sách (tối đa 5 MB, định dạng JPG/JPEG/PNG/WEBP)
- Tạo, duyệt, từ chối, gia hạn và trả phiếu mượn
- Báo cáo tổng quan, sách quá hạn, sách được mượn nhiều nhất và tồn kho
- Swagger UI và xác thực JWT

## Công nghệ

- .NET 11
- ASP.NET Core Web API
- Entity Framework Core 11
- Microsoft SQL Server / SQL Server LocalDB
- JWT Bearer Authentication
- Swagger / OpenAPI

## Cấu trúc dự án

```text
LibraryManagement_Solution/
├── LibraryManagement.slnx       # Solution Visual Studio
├── Library.Data/
│   ├── ApplicationDbContext.cs  # DbContext và cấu hình Entity Framework
│   ├── Entities/                # Các entity: User, Reader, Book, ...
│   └── Migrations/              # EF Core migrations
└── Library.Backend/
    ├── Controllers/             # REST API controllers
    ├── Models/                  # DTO và response models
    ├── Services/                # JWT và lưu trữ file
    ├── wwwroot/uploads/covers/  # Ảnh bìa sách
    ├── appsettings.example.json
    └── Program.cs
```

## Yêu cầu môi trường

- .NET 11 SDK
- Visual Studio 2026 hoặc Visual Studio Code
- SQL Server hoặc SQL Server LocalDB
- SQL Server Management Studio (không bắt buộc)

Kiểm tra SDK:

```powershell
dotnet --version
```

## Cài đặt

### 1. Clone dự án

```powershell
git clone https://github.com/truong-2005/LibraryManagement_Solution.git
cd LibraryManagement_Solution
```

### 2. Khôi phục package

```powershell
dotnet restore LibraryManagement.slnx
```

### 3. Cấu hình kết nối cơ sở dữ liệu

Sao chép file cấu hình mẫu:

```powershell
Copy-Item Library.Backend/appsettings.example.json Library.Backend/appsettings.Development.json
```

Cập nhật `ConnectionStrings:DefaultConnection` trong `Library.Backend/appsettings.Development.json` hoặc `Library.Backend/appsettings.json`.

Ví dụ dùng SQL Server LocalDB:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=LibraryManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

Ví dụ dùng SQL Server xác thực bằng tài khoản:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=LibraryManagementDb;User Id=sa;Password=YOUR_PASSWORD;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

Không commit mật khẩu hoặc khóa bí mật thật vào Git.

### 4. Cấu hình JWT

Cập nhật phần `Jwt` trong file cấu hình ứng dụng:

```json
{
  "Jwt": {
    "Key": "REPLACE_WITH_A_RANDOM_SECRET_AT_LEAST_32_CHARACTERS_LONG",
    "Issuer": "LibraryManagement",
    "Audience": "LibraryManagementClient",
    "ExpireMinutes": 480
  }
}
```

`Key` nên có ít nhất 32 ký tự và chỉ dùng giá trị bí mật riêng cho từng môi trường.

### 5. Tạo cơ sở dữ liệu

Chạy migration từ thư mục gốc:

```powershell
dotnet ef database update --project Library.Data --startup-project Library.Backend
```

Nếu chưa có công cụ EF Core:

```powershell
dotnet tool install --global dotnet-ef
```

Khi thay đổi entity, tạo migration mới:

```powershell
dotnet ef migrations add TenMigration --project Library.Data --startup-project Library.Backend
```

## Chạy ứng dụng

### Visual Studio

1. Mở `LibraryManagement.slnx`.
2. Chọn `Library.Backend` làm Startup Project.
3. Chọn profile `http` hoặc `https`.
4. Nhấn `F5` hoặc `Ctrl+F5`.

### Command line

```powershell
dotnet run --project Library.Backend --launch-profile https
```

Hoặc chạy HTTP:

```powershell
dotnet run --project Library.Backend --launch-profile http
```

URL mặc định:

- HTTP: `http://localhost:5015`
- HTTPS: `https://localhost:7131`
- Swagger: `http://localhost:5015/swagger` hoặc `https://localhost:7131/swagger`
- Trang gốc `/` tự động chuyển đến Swagger.

## Sử dụng API

Swagger có nút **Authorize** để nhập JWT. API đăng nhập trả về token; gửi token bằng header:

```http
Authorization: Bearer <jwt-token>
```

Một số nhóm endpoint chính:

| Nhóm | Endpoint | Quyền |
|---|---|---|
| Xác thực | `/api/auth` | Công khai hoặc đăng nhập tùy endpoint |
| Người dùng | `/api/users` | `ADMIN` |
| Độc giả | `/api/readers` | `LIBRARIAN` hoặc tài khoản đọc hồ sơ của mình |
| Danh mục | `/api/categories` | Đăng nhập; thao tác thay đổi cần nhân viên |
| Sách | `/api/books` | Đăng nhập; thao tác thay đổi cần nhân viên |
| Mượn/trả | `/api/borrow` | `READER` hoặc nhân viên tùy endpoint |
| Báo cáo | `/api/reports` | `ADMIN`, `LIBRARIAN` |

Vai trò trong hệ thống:

- `ADMIN`: Quản trị hệ thống và quản lý người dùng
- `LIBRARIAN`: Thao tác nghiệp vụ thư viện
- `READER`: Độc giả

## Upload ảnh bìa

Endpoint upload:

```http
POST /api/books/{id}/cover
Content-Type: multipart/form-data
```

File được lưu trong `Library.Backend/wwwroot/uploads/covers` và truy cập thông qua đường dẫn tương đối được API trả về.

## Build và kiểm tra

Build toàn bộ solution:

```powershell
dotnet build LibraryManagement.slnx
```

Liệt kê migration:

```powershell
dotnet ef migrations list --project Library.Data --startup-project Library.Backend
```

## Xử lý lỗi thường gặp

### Không kết nối được SQL Server

- Kiểm tra SQL Server hoặc LocalDB đã được khởi động.
- Kiểm tra chuỗi kết nối trong `appsettings.Development.json`.
- Nếu dùng SQL Server từ xa, bật TCP/IP và cho phép port `1433` trong firewall.
- Kiểm tra `TrustServerCertificate=True` trong môi trường development.

### `dotnet ef` không được nhận diện

Cài công cụ EF Core:

```powershell
dotnet tool install --global dotnet-ef
dotnet tool update --global dotnet-ef
```

### Swagger không mở

- Kiểm tra ứng dụng đã chạy thành công.
- Dùng đúng cổng trong `Library.Backend/Properties/launchSettings.json`.
- Dừng process cũ đang chiếm cổng `5015` hoặc `7131` trước khi chạy lại.

## Đóng góp

Mọi đóng góp đều được chào đón:

1. Fork repository.
2. Tạo nhánh tính năng: `git checkout -b feature/ten-tinh-nang`.
3. Commit thay đổi: `git commit -m "feat: mô tả thay đổi"`.
4. Push nhánh: `git push origin feature/ten-tinh-nang`.
5. Tạo Pull Request trên GitHub.

## Bảo mật

- Không commit `appsettings.Development.json` nếu chứa thông tin đăng nhập hoặc khóa JWT thật.
- Dùng biến môi trường hoặc Secret Manager cho môi trường production.
- Thay khóa JWT mặc định trước khi triển khai.
- Bật HTTPS và giới hạn CORS trong môi trường production.
