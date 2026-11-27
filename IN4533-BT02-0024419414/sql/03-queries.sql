-- 03-queries.sql: Ba truy van theo yeu cau he thong EduHub Mini

-- (a) Ho ten thanh vien va ten khoa hoc cua cac phieu confirmed, sap xep theo ho ten
SELECT
    m.full_name,
    c.title
FROM registrations r
JOIN members m ON r.member_id = m.id
JOIN courses c ON r.course_id = c.id
WHERE r.status = 'confirmed'
ORDER BY m.full_name ASC;

-- (b) So phieu dang ky cua tung khoa hoc, ke ca khoa chua co phieu nao. -- Left join vì cần giữ lại khóa học không có phiếu đăng ký của khóa đó sẽ bằng 0
SELECT
    c.title,
    COUNT(r.id) AS so_dang_ky
FROM courses c
LEFT JOIN registrations r ON r.course_id = c.id
GROUP BY c.id, c.title
ORDER BY c.id;

-- (c) Cac thanh vien chua dang ky khoa nao
SELECT
    m.id,
    m.full_name,
    m.email
FROM members m
LEFT JOIN registrations r ON r.member_id = m.id
WHERE r.id IS NULL
ORDER BY m.id;