CREATE TABLE members (
    id          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name   VARCHAR(100) NOT NULL,
    email       VARCHAR(150) NOT NULL UNIQUE,
    joined_at   TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE courses (
    id          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    title       VARCHAR(200) NOT NULL,
    capacity    INT NOT NULL CHECK (capacity > 0)
);

CREATE TABLE registrations (
    id              INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    member_id       INT NOT NULL REFERENCES members (id),
    course_id       INT NOT NULL REFERENCES courses (id),
    status          VARCHAR(20) NOT NULL DEFAULT 'pending',
    registered_at   TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (member_id, course_id)
);

CREATE INDEX ix_reg_course ON registrations (course_id);

INSERT INTO members (full_name, email) VALUES
('Nguyễn An', 'an@dthu.edu.vn'),
('Trần Bình', 'binh@dthu.edu.vn'),
('Lê Chi', 'chi@dthu.edu.vn');

-- Thêm khóa học
INSERT INTO courses (title, capacity) VALUES
('Lập trình Web', 2), 
('Cơ sở dữ liệu', 40);

-- Thêm dữ liệu đăng ký (Lê Chi chưa đăng ký khóa nào)
INSERT INTO registrations (member_id, course_id) VALUES 
(1, 1), (1, 2), (2, 1);

-- CAU 1: LIET KE CAC KHOA HOC MA NGUYEN AN DA DANG KY
SELECT c.title AS ten_khoa_hoc
FROM courses c
JOIN registrations r ON c.id = r.course_id
JOIN members m ON m.id = r.member_id
WHERE m.full_name = 'Nguyễn An';

-- CAU 2: 
SELECT c.title AS ten_khoa_hoc, COUNT(r.member_id) AS so_thanh_vien
FROM courses c
LEFT JOIN registrations r ON c.id = r.course_id
GROUP BY c.id, c.title
ORDER BY so_thanh_vien DESC;

-- CAU 3: 
BEGIN;

INSERT INTO registrations (member_id, course_id)
VALUES (
    (SELECT id FROM members WHERE full_name = 'Lê Chi'),
    (SELECT id FROM courses WHERE title = 'Cơ sở dữ liệu')
);

COMMIT;

-- Câu lệnh SELECT kiểm tra kết quả sau khi chuyển
SELECT m.full_name, c.title, r.status
FROM registrations r
JOIN members m ON m.id = r.member_id
JOIN courses c ON c.id = r.course_id
WHERE m.full_name = 'Lê Chi';