-- Seed pod realne API: testowi uzytkownicy, lekarze, terminy, skierowania.
-- Hasla: pbkdf2_sha256 (format zgodny z MediCareApi/Db.cs). Haslo dla wszystkich: test1234

INSERT INTO users (name, surname, pesel, email, phone, password_hash, login, data_ur) VALUES
('Lenny','Kowalski','98641211112','lenny@example.com','600100200','pbkdf2_sha256$100000$QUFBQUFBQUFBQUFBQUFBQQ==$fSbiiOO8geEcpVLiVGsdkXGJvq85Xai50mG/czT2cDE=','lenny','1998-04-12'),
('Maria','Nowak','01710322220','maria@example.com','601100300','pbkdf2_sha256$100000$QkJCQkJCQkJCQkJCQkJCQg==$No47QWlvDxlEKLNYDAZmzIqlwh5KXQx81qNyn429AmQ=','maria','2001-11-03'),
('Janek','Wisniewski','75662533335','janek@example.com','602200400','pbkdf2_sha256$100000$Q0NDQ0NDQ0NDQ0NDQ0NDQw==$3O1CT+Hn8kjunhk36sFRolLvZ1OJMYXlbkIGRRED84A=','janek','1975-06-25');

INSERT INTO doctors (name, surname, specialty_id, hospital_id) VALUES
('Anna','Wisniewska',1,1),
('Piotr','Zielinski',1,9),
('Ewa','Kowalczyk',2,4),
('Marek','Lewandowski',3,5),
('Zofia','Kaminska',4,6),
('Tomasz','Szymanski',4,15),
('Magda','Wojcik',5,2),
('Jakub','Dabrowski',1,10);

INSERT INTO appointments (hospital_id, specialty_id, doctor_id, start_date, status_id)
SELECT d.hospital_id, d.specialty_id, d.id,
       ((CURRENT_DATE + offs.day) + offs.h::time) AS start_date,
       (SELECT id FROM statuses WHERE name = 'available')
FROM doctors d
CROSS JOIN (VALUES (1, '09:00'::time),(2, '10:00'::time),(3, '11:00'::time),(4, '12:00'::time),(5, '13:00'::time),(6, '14:00'::time),(7, '15:00'::time),(8, '08:00'::time),(9, '09:00'::time),(10, '10:00'::time),(11, '11:00'::time),(12, '12:00'::time)) AS offs(day, h)
ORDER BY 4;
INSERT INTO referrals (patient_id, specialty_id, number, issue_date) VALUES
((SELECT id FROM users WHERE login='lenny'), 1, 'kar123456', CURRENT_DATE - 7),
((SELECT id FROM users WHERE login='lenny'), 4, 'der765432', CURRENT_DATE - 3);

