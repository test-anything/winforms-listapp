-- حذف كل الكائنات (احذر: يحذف البيانات)
DROP VIEW v_appointments;
DROP PACKAGE clinic_pkg;
DROP TABLE appointments PURGE;
DROP TABLE patients PURGE;
DROP TABLE doctors PURGE;
DROP TABLE appointment_status_lk PURGE;
DROP TABLE gender_lk PURGE;
DROP SEQUENCE patients_seq;
DROP SEQUENCE doctors_seq;
DROP SEQUENCE appointments_seq;
