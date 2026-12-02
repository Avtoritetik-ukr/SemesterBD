CREATE TABLE departments (
    id SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL UNIQUE
);

CREATE TABLE teachers (
    id SERIAL PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    academic_degree VARCHAR(100) NOT NULL,
    department_id INT NOT NULL REFERENCES departments(id) ON DELETE RESTRICT
);

CREATE TABLE students (
    id SERIAL PRIMARY KEY,
    full_name VARCHAR(100) NOT NULL,
    group_code VARCHAR(20) NOT NULL,
    email VARCHAR(100) UNIQUE
);

CREATE TABLE student_cards (
    student_id INT PRIMARY KEY REFERENCES students(id) ON DELETE CASCADE,
    card_number VARCHAR(50) NOT NULL UNIQUE,
    issue_date DATE NOT NULL
);

CREATE TABLE courses (
    id SERIAL PRIMARY KEY,
    title VARCHAR(150) NOT NULL,
    credits INT NOT NULL CHECK (credits > 0),
    teacher_id INT NOT NULL REFERENCES teachers(id) ON DELETE RESTRICT
);

CREATE TABLE student_courses (
    student_id INT NOT NULL REFERENCES students(id) ON DELETE CASCADE,
    course_id INT NOT NULL REFERENCES courses(id) ON DELETE CASCADE,
    enrollment_date DATE NOT NULL DEFAULT CURRENT_DATE,
    grade INT,
    PRIMARY KEY (student_id, course_id)
);

CREATE TABLE grade_audit_logs (
    log_id SERIAL PRIMARY KEY,
    student_id INT NOT NULL,
    course_id INT NOT NULL,
    old_grade INT,
    new_grade INT,
    changed_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE users (
    id SERIAL PRIMARY KEY,
    username VARCHAR(50) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    role VARCHAR(20) NOT NULL CHECK (role IN ('Deanery', 'Department')),
    full_name VARCHAR(100) NOT NULL
);

CREATE INDEX idx_students_group_code ON students(group_code);
CREATE INDEX idx_students_full_name ON students(full_name);
CREATE INDEX idx_teachers_department_id ON teachers(department_id);
CREATE INDEX idx_courses_teacher_id ON courses(teacher_id);

CREATE OR REPLACE FUNCTION get_student_scholarship_status(p_student_id INT)
RETURNS TEXT AS $$
DECLARE
    rec RECORD;
    v_total_grade NUMERIC := 0;
    v_course_count INT := 0;
    v_has_fail BOOLEAN := FALSE;
    v_avg NUMERIC;
BEGIN
    FOR rec IN
        SELECT grade
        FROM student_courses
        WHERE student_id = p_student_id AND grade IS NOT NULL
    LOOP
        v_course_count := v_course_count + 1;
        v_total_grade := v_total_grade + rec.grade;
        IF rec.grade < 60 THEN
            v_has_fail := TRUE;
        END IF;
    END LOOP;

    IF v_course_count = 0 THEN
        RETURN 'Немає виставлених оцінок';
    END IF;

    IF v_has_fail THEN
        RETURN 'Не допущено до стипендії (є оцінка нижче 60 балів)';
    END IF;

    v_avg := ROUND(v_total_grade / v_course_count, 2);

    RETURN CASE
        WHEN v_avg >= 90 THEN 'Підвищена стипендія (середній бал: ' || v_avg || ')'
        WHEN v_avg >= 75 THEN 'Звичайна стипендія (середній бал: ' || v_avg || ')'
        ELSE 'Без стипендії (середній бал: ' || v_avg || ')'
    END;
END;
$$ LANGUAGE plpgsql;

CREATE OR REPLACE PROCEDURE upsert_student_grade(
    p_student_id INT,
    p_course_id INT,
    p_grade INT
)
LANGUAGE plpgsql
AS $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM student_courses
        WHERE student_id = p_student_id AND course_id = p_course_id
    ) THEN
        UPDATE student_courses
        SET grade = p_grade
        WHERE student_id = p_student_id AND course_id = p_course_id;
    ELSE
        INSERT INTO student_courses (student_id, course_id, enrollment_date, grade)
        VALUES (p_student_id, p_course_id, CURRENT_DATE, p_grade);
    END IF;
END;
$$;

CREATE OR REPLACE FUNCTION validate_course_grade()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.grade IS NOT NULL AND (NEW.grade < 0 OR NEW.grade > 100) THEN
        RAISE EXCEPTION 'Помилка: оцінка (%) має бути в межах від 0 до 100 балів!', NEW.grade;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_before_grade_check
BEFORE INSERT OR UPDATE ON student_courses
FOR EACH ROW
EXECUTE FUNCTION validate_course_grade();

CREATE OR REPLACE FUNCTION log_grade_update()
RETURNS TRIGGER AS $$
BEGIN
    IF TG_OP = 'INSERT' AND NEW.grade IS NOT NULL THEN
        INSERT INTO grade_audit_logs (student_id, course_id, old_grade, new_grade, changed_at)
        VALUES (NEW.student_id, NEW.course_id, NULL, NEW.grade, NOW());
    ELSIF TG_OP = 'UPDATE' AND OLD.grade IS DISTINCT FROM NEW.grade THEN
        INSERT INTO grade_audit_logs (student_id, course_id, old_grade, new_grade, changed_at)
        VALUES (NEW.student_id, NEW.course_id, OLD.grade, NEW.grade, NOW());
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_after_grade_audit
AFTER INSERT OR UPDATE ON student_courses
FOR EACH ROW
EXECUTE FUNCTION log_grade_update();

CREATE VIEW v_student_analytics AS
SELECT
    s.id AS student_id,
    s.full_name,
    s.group_code,
    s.email,
    scard.card_number,
    COUNT(sc.course_id) AS courses_count,
    COALESCE(ROUND(AVG(sc.grade), 2), 0) AS avg_grade,
    COALESCE(SUM(CASE WHEN sc.grade >= 60 THEN c.credits ELSE 0 END), 0) AS earned_credits,
    COUNT(CASE WHEN sc.grade < 60 THEN 1 END) AS debts_count,
    get_student_scholarship_status(s.id) AS scholarship_status
FROM students s
LEFT JOIN student_cards scard ON s.id = scard.student_id
LEFT JOIN student_courses sc ON s.id = sc.student_id
LEFT JOIN courses c ON sc.course_id = c.id
GROUP BY s.id, s.full_name, s.group_code, s.email, scard.card_number;

INSERT INTO users (username, password_hash, role, full_name) VALUES
('deanery', encode(sha256('dean123'::bytea), 'hex'), 'Deanery', 'Працівник деканату ФІТ'),
('department', encode(sha256('dept123'::bytea), 'hex'), 'Department', 'Завідувач кафедри ІПЗ');

INSERT INTO departments (name) VALUES
('Кафедра інженерії програмного забезпечення'),
('Кафедра комп''ютерних наук'),
('Кафедра кібербезпеки');

INSERT INTO teachers (full_name, academic_degree, department_id) VALUES
('Ніщеменко Дмитро Олександрович', 'Старший викладач', 1),
('Іванов Іван Іванович', 'Доцент', 1),
('Сидоренко Олена Василівна', 'Професор', 2);

INSERT INTO students (full_name, group_code, email) VALUES
('Кармаза Максим Олександрович', 'ІПЗ-34', 'karmaza.m@duikt.edu.ua'),
('Шевченко Тарас Григорович', 'ІПЗ-34', 'shevchenko.t@duikt.edu.ua'),
('Коваленко Анна Сергіївна', 'ІПЗ-31', 'kovalenko.a@duikt.edu.ua'),
('Бондар Юрій Олегович', 'КН-32', 'bondar.y@duikt.edu.ua');

INSERT INTO student_cards (student_id, card_number, issue_date) VALUES
(1, 'KB123456', '2024-09-01'),
(2, 'KB123457', '2024-09-01'),
(3, 'KB123458', '2024-09-01'),
(4, 'KB123459', '2024-09-01');

INSERT INTO courses (title, credits, teacher_id) VALUES
('Технології проєктування та адміністрування баз даних та сховищ даних', 5, 1),
('Архітектура та проєктування програмного забезпечення', 4, 2),
('Алгоритми та структури даних', 5, 3);

CALL upsert_student_grade(1, 1, 95);
CALL upsert_student_grade(1, 2, 91);
CALL upsert_student_grade(2, 1, 78);
CALL upsert_student_grade(2, 3, 82);
CALL upsert_student_grade(3, 2, 68);
CALL upsert_student_grade(3, 3, 55);