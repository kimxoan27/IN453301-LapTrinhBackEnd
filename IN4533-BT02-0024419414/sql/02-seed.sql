-- 02-seed.sql: Nap du lieu mau cho he thong EduHub Mini (PostgreSQL)

TRUNCATE TABLE registrations, courses, members RESTART IDENTITY CASCADE;

INSERT INTO members (full_name, email, phone) VALUES
    ('Nguyen An', 'an.nguyen@eduhub.vn', '0901234562'),
    ('Tran Ngoc Bich', 'bich.tran@eduhub.vn', '0901234564'),
    ('Le Hoang Cuong', 'cuong.le@eduhub.vn', '0901234566'),
    ('Pham Minh Dung', 'dung.pham@eduhub.vn', '0901234568'),
    ('Vu Thanh Ha', 'ha.vu@eduhub.vn', '0901234570');

INSERT INTO courses (code, title, description, credits, capacity) VALUES
    ('IN4533', 'Lap trinh Back End', 'Xay dung RESTful API va lam viec voi PostgreSQL', 4, 50),
    ('IN4529', 'Lap trinh Front End', 'Phat trien giao dien web voi HTML, CSS va JavaScript', 4, 50),
    ('CS3102', 'Co so du lieu nang cao', 'Thiet ke luoc do, rang buoc va toi uu truy van SQL', 4, 40),
    ('SE2104', 'Kiem thu phan mem', 'Kiem thu chuc nang, kiem thu tich hop va kiem thu API', 4, 40),
    ('AI3010', 'Tri tue nhan tao', 'Nhap mon AI va hoc may co ban', 4, 35);

INSERT INTO registrations (member_id, course_id, status) VALUES
    (1, 1, 'confirmed'),
    (1, 2, 'confirmed'),
    (2, 1, 'confirmed'),
    (2, 3, 'pending'),
    (3, 1, 'pending'),
    (3, 4, 'cancelled'),
    (4, 2, 'confirmed'),
    (4, 3, 'pending');

-- Xem thử dữ liệu từng bảng
SELECT * FROM members ORDER BY id;
SELECT * FROM courses ORDER BY id;
SELECT * FROM registrations ORDER BY id;