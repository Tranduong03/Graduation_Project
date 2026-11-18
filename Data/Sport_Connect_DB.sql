-- ==========================================
-- PHẦN 1: TẠO CẤU TRÚC BẢNG (SCHEMA)
-- ==========================================

CREATE TABLE [Users] (
  [id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT (NEWID()),
  [username] NVARCHAR(255) UNIQUE NOT NULL,
  [email] NVARCHAR(255) UNIQUE NOT NULL,
  [password_hash] NVARCHAR(255) NOT NULL,
  [full_name] NVARCHAR(255),
  [phone] NVARCHAR(50),
  [avatar_url] NVARCHAR(MAX),
  [trust_score] FLOAT DEFAULT 5.0,
  [no_show_count] INT DEFAULT 0,
  [created_at] DATETIME DEFAULT (GETDATE()),
  [status] BIT DEFAULT 1
)
GO

CREATE TABLE [Roles] (
  [id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT (NEWID()),
  [role_name] NVARCHAR(50) UNIQUE NOT NULL,
  [description] NVARCHAR(255)
)
GO

CREATE TABLE [User_Role] (
  [user_id] UNIQUEIDENTIFIER REFERENCES [Users]([id]),
  [role_id] UNIQUEIDENTIFIER REFERENCES [Roles]([id]),
  PRIMARY KEY ([user_id], [role_id])
)
GO

CREATE TABLE [Permissions] (
  [id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT (NEWID()),
  [permission_code] NVARCHAR(255) UNIQUE NOT NULL,
  [permission_name] NVARCHAR(255) NOT NULL,
  [description] NVARCHAR(MAX)
)
GO

CREATE TABLE [Role_Permission] (
  [role_id] UNIQUEIDENTIFIER REFERENCES [Roles]([id]),
  [permission_id] UNIQUEIDENTIFIER REFERENCES [Permissions]([id]),
  PRIMARY KEY ([role_id], [permission_id])
)
GO

CREATE TABLE [Venues] (
  [id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT (NEWID()),
  [owner_id] UNIQUEIDENTIFIER REFERENCES [Users]([id]),
  [name] NVARCHAR(255) NOT NULL,
  [address] NVARCHAR(MAX) NOT NULL,
  [bank_qr_url] NVARCHAR(MAX), 
  [created_at] DATETIME DEFAULT (GETDATE()),
  [status] NVARCHAR(50) DEFAULT 'ACTIVE'
)
GO

CREATE TABLE [Bookings] (
  [id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT (NEWID()),
  [booker_id] UNIQUEIDENTIFIER REFERENCES [Users]([id]), 
  [venue_id] UNIQUEIDENTIFIER REFERENCES [Venues]([id]),
  [start_time] DATETIME NOT NULL,
  [end_time] DATETIME NOT NULL,
  [total_price] DECIMAL(18,2) NOT NULL,
  [receipt_url] NVARCHAR(MAX), 
  [status] NVARCHAR(50) NOT NULL, 
  [created_at] DATETIME DEFAULT (GETDATE())
)
GO

CREATE TABLE [Matches] (
  [id] UNIQUEIDENTIFIER PRIMARY KEY DEFAULT (NEWID()),
  [booking_id] UNIQUEIDENTIFIER UNIQUE REFERENCES [Bookings]([id]), 
  [host_id] UNIQUEIDENTIFIER REFERENCES [Users]([id]), 
  [title] NVARCHAR(255) NOT NULL,
  [skill_level] NVARCHAR(50), 
  [max_players] INT NOT NULL,
  [fee_per_player] DECIMAL(18,2) NOT NULL,
  [status] NVARCHAR(50) DEFAULT 'OPEN', 
  [created_at] DATETIME DEFAULT (GETDATE())
)
GO

CREATE TABLE [Match_Players] (
  [match_id] UNIQUEIDENTIFIER REFERENCES [Matches]([id]),
  [user_id] UNIQUEIDENTIFIER REFERENCES [Users]([id]),
  [joined_at] DATETIME DEFAULT (GETDATE()),
  [status] NVARCHAR(50) DEFAULT 'PENDING', 
  PRIMARY KEY ([match_id], [user_id])
)
GO

-- Thêm chú thích cho các cột quan trọng
EXEC sp_addextendedproperty @name=N'MS_Description', @value=N'Trạng thái: HOLDING, PENDING, CONFIRMED, CANCELLED', @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=N'Bookings', @level2type=N'COLUMN', @level2name=N'status';
EXEC sp_addextendedproperty @name=N'MS_Description', @value=N'Trạng thái: OPEN, FULL, COMPLETED, CANCELLED', @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=N'Matches', @level2type=N'COLUMN', @level2name=N'status';
EXEC sp_addextendedproperty @name=N'MS_Description', @value=N'Trạng thái: PENDING, APPROVED, REJECTED, NO_SHOW', @level0type=N'SCHEMA', @level0name=N'dbo', @level1type=N'TABLE', @level1name=N'Match_Players', @level2type=N'COLUMN', @level2name=N'status';
GO

-- ==========================================
-- PHẦN 2: SEED DATA
-- ==========================================

DECLARE @AdminRoleId UNIQUEIDENTIFIER = NEWID();
DECLARE @OwnerRoleId UNIQUEIDENTIFIER = NEWID();
DECLARE @PlayerRoleId UNIQUEIDENTIFIER = NEWID();

DECLARE @AdminId UNIQUEIDENTIFIER = NEWID();
DECLARE @OwnerId UNIQUEIDENTIFIER = NEWID();
DECLARE @HostId UNIQUEIDENTIFIER = NEWID();
DECLARE @GuestId UNIQUEIDENTIFIER = NEWID();

DECLARE @VenueId UNIQUEIDENTIFIER = NEWID();
DECLARE @BookingId UNIQUEIDENTIFIER = NEWID();
DECLARE @MatchId UNIQUEIDENTIFIER = NEWID();

-- 1. Seed Roles
INSERT INTO [Roles] ([id], [role_name], [description]) VALUES
(@AdminRoleId, 'ADMIN', N'Quản trị viên hệ thống'),
(@OwnerRoleId, 'OWNER', N'Chủ sân thể thao'),
(@PlayerRoleId, 'PLAYER', N'Người chơi (Bao gồm Host & Guest)');

-- 2. Seed Permissions & Gán quyền RBAC
DECLARE @Perms TABLE (Code NVARCHAR(255), ID UNIQUEIDENTIFIER);
INSERT INTO [Permissions] ([permission_code], [permission_name])
OUTPUT inserted.permission_code, inserted.id INTO @Perms
VALUES
('MANAGE_SYSTEM', N'Quản trị hệ thống'),
('MANAGE_VENUE', N'Quản lý sân bãi'),
('CONFIRM_BOOKING', N'Xác nhận đặt sân'),
('CREATE_BOOKING', N'Thực hiện đặt sân'),
('CREATE_MATCH', N'Tạo nhóm/kèo đấu'),
('JOIN_MATCH', N'Tham gia nhóm/kèo đấu');

INSERT INTO [Role_Permission] (role_id, permission_id) SELECT @AdminRoleId, ID FROM @Perms;
INSERT INTO [Role_Permission] (role_id, permission_id) SELECT @OwnerRoleId, ID FROM @Perms WHERE Code IN ('MANAGE_VENUE', 'CONFIRM_BOOKING');
INSERT INTO [Role_Permission] (role_id, permission_id) SELECT @PlayerRoleId, ID FROM @Perms WHERE Code IN ('CREATE_BOOKING', 'CREATE_MATCH', 'JOIN_MATCH');

-- 3. Seed Users
INSERT INTO [Users] ([id], [username], [email], [password_hash], [full_name]) VALUES
(@AdminId, 'admin', 'admin@sportconnect.com', 'hash123', N'Quản trị viên'),
(@OwnerId, 'chusan_a', 'owner@gmail.com', 'hash123', N'Nguyễn Chủ Sân'),
(@HostId, 'player_host', 'host@gmail.com', 'hash123', N'Trần Tổ Chức'),
(@GuestId, 'player_guest', 'guest@gmail.com', 'hash123', N'Lê Vãng Lai');

-- 4. Seed User_Role
INSERT INTO [User_Role] ([user_id], [role_id]) VALUES
(@AdminId, @AdminRoleId),
(@OwnerId, @OwnerRoleId),
(@HostId, @PlayerRoleId),
(@GuestId, @PlayerRoleId);

-- 5. Seed Venue (Tạo sân)
INSERT INTO [Venues] ([id], [owner_id], [name], [address], [bank_qr_url]) VALUES
(@VenueId, @OwnerId, N'Sân Cầu Lông Kỳ Hòa', N'Quận 10, TP.HCM', 'https://qr-link.com/img.png');

-- 6. Seed Booking (Host đặt sân và Owner đã xác nhận)
INSERT INTO [Bookings] ([id], [booker_id], [venue_id], [start_time], [end_time], [total_price], [receipt_url], [status]) VALUES
(@BookingId, @HostId, @VenueId, '2026-05-01 18:00:00', '2026-05-01 20:00:00', 200000, 'https://receipt-link.com/img.png', 'CONFIRMED');

-- 7. Seed Match (Host tạo kèo từ Booking đã xác nhận)
INSERT INTO [Matches] ([id], [booking_id], [host_id], [title], [skill_level], [max_players], [fee_per_player], [status]) VALUES
(@MatchId, @BookingId, @HostId, N'Giao lưu cầu lông tối thứ 6', N'TRUNG BÌNH', 4, 50000, 'OPEN');

-- 8. Seed Match_Players (Guest xin vào kèo và đã được duyệt)
INSERT INTO [Match_Players] ([match_id], [user_id], [status]) VALUES
(@MatchId, @GuestId, 'APPROVED');
GO