-- Organ donation project | Fictional South Indian demonstration cases
-- Run after organ_donation_schema.sql in MySQL Workbench. If you renamed the
-- database, edit the USE statement below. The procedure runs one transaction.
-- Running the completed script again skips this dataset.
USE organ_donation_v2;

DELIMITER $$
CREATE PROCEDURE seed_organ_donation_cases_20261201()
seed: BEGIN
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;
    IF EXISTS (SELECT 1 FROM `User` WHERE Username = 'demo_od_20261201_coordinator') THEN
        ROLLBACK;
        SELECT 'These demo cases have already been loaded.' AS Seed_Result;
        LEAVE seed;
    END IF;

    -- Demo users are inactive. The stored marker disables password authentication.
    INSERT INTO `User` (`Username`, `Password_Hash`, `Role`, `Is_Active`)
    VALUES
        ('demo_od_20261201_coordinator', '!', 'Coordinator', 0),
        ('demo_od_20261201_lab', '!', 'Lab technician', 0),
        ('demo_od_20261201_icu', '!', 'ICU nurse', 0);

    -- Fictional hospitals. Contact labels are placeholders.
    INSERT INTO `Hospital` (`Hospital_Name`, `Hospital_Tier`, `City`, `Contact_Number`)
    VALUES
        ('Neralu District Hospital', 'Secondary', 'Bengaluru', 'DEMO-H01');
    SET @demo_h1 = LAST_INSERT_ID();
    INSERT INTO `Hospital` (`Hospital_Name`, `Hospital_Tier`, `City`, `Contact_Number`)
    VALUES
        ('Mallige Transplant Centre', 'Tertiary', 'Bengaluru', 'DEMO-H02');
    SET @demo_h2 = LAST_INSERT_ID();
    INSERT INTO `Hospital` (`Hospital_Name`, `Hospital_Tier`, `City`, `Contact_Number`)
    VALUES
        ('Marudam District Hospital', 'Secondary', 'Chennai', 'DEMO-H03');
    SET @demo_h3 = LAST_INSERT_ID();
    INSERT INTO `Hospital` (`Hospital_Name`, `Hospital_Tier`, `City`, `Contact_Number`)
    VALUES
        ('Vaanam Transplant Centre', 'Tertiary', 'Chennai', 'DEMO-H04');
    SET @demo_h4 = LAST_INSERT_ID();
    INSERT INTO `Hospital` (`Hospital_Name`, `Hospital_Tier`, `City`, `Contact_Number`)
    VALUES
        ('Kayal District Hospital', 'Secondary', 'Kochi', 'DEMO-H05');
    SET @demo_h5 = LAST_INSERT_ID();
    INSERT INTO `Hospital` (`Hospital_Name`, `Hospital_Tier`, `City`, `Contact_Number`)
    VALUES
        ('Mazha Transplant Centre', 'Tertiary', 'Kochi', 'DEMO-H06');
    SET @demo_h6 = LAST_INSERT_ID();

    -- Reuse specializations or vital types already defined in the project.
    INSERT INTO `Specialization` (`Specialization_Name`)
    VALUES
        ('Critical care')
    ON DUPLICATE KEY UPDATE Specialization_ID = LAST_INSERT_ID(Specialization_ID);
    SET @demo_spec1 = LAST_INSERT_ID();
    INSERT INTO `Specialization` (`Specialization_Name`)
    VALUES
        ('Transplant surgery')
    ON DUPLICATE KEY UPDATE Specialization_ID = LAST_INSERT_ID(Specialization_ID);
    SET @demo_spec2 = LAST_INSERT_ID();
    INSERT INTO `Specialization` (`Specialization_Name`)
    VALUES
        ('Nephrology')
    ON DUPLICATE KEY UPDATE Specialization_ID = LAST_INSERT_ID(Specialization_ID);
    SET @demo_spec3 = LAST_INSERT_ID();
    INSERT INTO `Specialization` (`Specialization_Name`)
    VALUES
        ('Anaesthesiology')
    ON DUPLICATE KEY UPDATE Specialization_ID = LAST_INSERT_ID(Specialization_ID);
    SET @demo_spec4 = LAST_INSERT_ID();
    INSERT INTO `Vital_Type` (`Vital_Name`, `Unit`)
    VALUES
        ('Systolic blood pressure', 'mmHg')
    ON DUPLICATE KEY UPDATE Vital_Type_ID = LAST_INSERT_ID(Vital_Type_ID);
    SET @demo_sbp = LAST_INSERT_ID();
    INSERT INTO `Vital_Type` (`Vital_Name`, `Unit`)
    VALUES
        ('Diastolic blood pressure', 'mmHg')
    ON DUPLICATE KEY UPDATE Vital_Type_ID = LAST_INSERT_ID(Vital_Type_ID);
    SET @demo_dbp = LAST_INSERT_ID();
    INSERT INTO `Vital_Type` (`Vital_Name`, `Unit`)
    VALUES
        ('Mean arterial pressure', 'mmHg')
    ON DUPLICATE KEY UPDATE Vital_Type_ID = LAST_INSERT_ID(Vital_Type_ID);
    SET @demo_map = LAST_INSERT_ID();
    INSERT INTO `Vital_Type` (`Vital_Name`, `Unit`)
    VALUES
        ('Heart rate', 'beats/min')
    ON DUPLICATE KEY UPDATE Vital_Type_ID = LAST_INSERT_ID(Vital_Type_ID);
    SET @demo_hr = LAST_INSERT_ID();
    INSERT INTO `Vital_Type` (`Vital_Name`, `Unit`)
    VALUES
        ('Respiratory rate', 'breaths/min')
    ON DUPLICATE KEY UPDATE Vital_Type_ID = LAST_INSERT_ID(Vital_Type_ID);
    SET @demo_rr = LAST_INSERT_ID();
    INSERT INTO `Vital_Type` (`Vital_Name`, `Unit`)
    VALUES
        ('Oxygen saturation', '%')
    ON DUPLICATE KEY UPDATE Vital_Type_ID = LAST_INSERT_ID(Vital_Type_ID);
    SET @demo_spo2 = LAST_INSERT_ID();
    INSERT INTO `Vital_Type` (`Vital_Name`, `Unit`)
    VALUES
        ('Body temperature', 'deg C')
    ON DUPLICATE KEY UPDATE Vital_Type_ID = LAST_INSERT_ID(Vital_Type_ID);
    SET @demo_temp = LAST_INSERT_ID();
    INSERT INTO `Vital_Type` (`Vital_Name`, `Unit`)
    VALUES
        ('Urine output rate', 'mL/hour')
    ON DUPLICATE KEY UPDATE Vital_Type_ID = LAST_INSERT_ID(Vital_Type_ID);
    SET @demo_urine = LAST_INSERT_ID();
    INSERT INTO `Vital_Type` (`Vital_Name`, `Unit`)
    VALUES
        ('End-tidal carbon dioxide', 'mmHg')
    ON DUPLICATE KEY UPDATE Vital_Type_ID = LAST_INSERT_ID(Vital_Type_ID);
    SET @demo_etco2 = LAST_INSERT_ID();
    INSERT INTO `Vital_Type` (`Vital_Name`, `Unit`)
    VALUES
        ('Central venous pressure', 'mmHg')
    ON DUPLICATE KEY UPDATE Vital_Type_ID = LAST_INSERT_ID(Vital_Type_ID);
    SET @demo_cvp = LAST_INSERT_ID();
    IF (SELECT COUNT(*) FROM Vital_Type WHERE (Vital_Name, Unit) IN (
        ('Systolic blood pressure', 'mmHg'),
        ('Diastolic blood pressure', 'mmHg'),
        ('Mean arterial pressure', 'mmHg'),
        ('Heart rate', 'beats/min'),
        ('Respiratory rate', 'breaths/min'),
        ('Oxygen saturation', '%'),
        ('Body temperature', 'deg C'),
        ('Urine output rate', 'mL/hour'),
        ('End-tidal carbon dioxide', 'mmHg'),
        ('Central venous pressure', 'mmHg'))) <> 10 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Unexpected vital unit. Check Vital_Type before importing.';
    END IF;

    -- Consultants, home hospitals and specialties.
    INSERT INTO `Consultant` (`Consultant_Name`, `Home_Hospital_ID`, `Availability_Status`)
    VALUES
        ('Meera Hegde', @demo_h1, 'Available');
    SET @demo_c1 = LAST_INSERT_ID();
    INSERT INTO `Consultant` (`Consultant_Name`, `Home_Hospital_ID`, `Availability_Status`)
    VALUES
        ('Ravi Narayan', @demo_h2, 'Available');
    SET @demo_c2 = LAST_INSERT_ID();
    INSERT INTO `Consultant` (`Consultant_Name`, `Home_Hospital_ID`, `Availability_Status`)
    VALUES
        ('Anitha Selvan', @demo_h3, 'Available');
    SET @demo_c3 = LAST_INSERT_ID();
    INSERT INTO `Consultant` (`Consultant_Name`, `Home_Hospital_ID`, `Availability_Status`)
    VALUES
        ('Kavin Iyer', @demo_h4, 'Available');
    SET @demo_c4 = LAST_INSERT_ID();
    INSERT INTO `Consultant` (`Consultant_Name`, `Home_Hospital_ID`, `Availability_Status`)
    VALUES
        ('Devika Menon', @demo_h5, 'Available');
    SET @demo_c5 = LAST_INSERT_ID();
    INSERT INTO `Consultant` (`Consultant_Name`, `Home_Hospital_ID`, `Availability_Status`)
    VALUES
        ('Ishan Varma', @demo_h6, 'On duty');
    SET @demo_c6 = LAST_INSERT_ID();
    INSERT INTO `Consultant_Specialization` (`Consultant_ID`, `Specialization_ID`)
    VALUES
        (@demo_c1, @demo_spec1),
        (@demo_c1, @demo_spec4),
        (@demo_c2, @demo_spec2),
        (@demo_c2, @demo_spec3),
        (@demo_c3, @demo_spec1),
        (@demo_c4, @demo_spec2),
        (@demo_c5, @demo_spec1),
        (@demo_c6, @demo_spec2),
        (@demo_c6, @demo_spec3);

    -- Five donors and six recipients. Hospital and patient IDs come from the inserts above.
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Arun Dev', '1983-05-21', 'Male', 'DEMO-P01');
    SET @demo_pd1 = LAST_INSERT_ID();
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Kavya Ramesh', '1991-02-08', 'Female', 'DEMO-P02');
    SET @demo_pd2 = LAST_INSERT_ID();
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Manu Kurien', '1979-09-17', 'Male', 'DEMO-P03');
    SET @demo_pd3 = LAST_INSERT_ID();
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Nisha Rao', '1987-07-03', 'Female', 'DEMO-P04');
    SET @demo_pd4 = LAST_INSERT_ID();
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Hari Menon', '1994-01-19', 'Male', 'DEMO-P05');
    SET @demo_pd5 = LAST_INSERT_ID();
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Leela Anand', '1985-03-07', 'Female', 'DEMO-P06');
    SET @demo_pr1 = LAST_INSERT_ID();
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Naveen Raj', '1976-06-11', 'Male', 'DEMO-P07');
    SET @demo_pr2 = LAST_INSERT_ID();
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Bhavya Mani', '1989-02-23', 'Female', 'DEMO-P08');
    SET @demo_pr3 = LAST_INSERT_ID();
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Sujith Das', '1982-10-14', 'Male', 'DEMO-P09');
    SET @demo_pr4 = LAST_INSERT_ID();
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Anjana Suresh', '1995-04-02', 'Female', 'DEMO-P10');
    SET @demo_pr5 = LAST_INSERT_ID();
    INSERT INTO `Patient` (`Patient_Name`, `Date_of_Birth`, `Gender`, `Contact`)
    VALUES
        ('Vivek Nair', '1978-08-29', 'Male', 'DEMO-P11');
    SET @demo_pr6 = LAST_INSERT_ID();
    INSERT INTO `Donor` (`Patient_ID`, `Hospital_ID`, `Donor_Status`, `Brain_Stem_Death_Cert_Ref`, `Brain_Stem_Death_Certified_At`)
    VALUES
        (@demo_pd1, @demo_h1, 'Recovery completed', 'DEMO-OD26-CERT-01', '2026-11-23 06:30:00');
    SET @demo_d1 = LAST_INSERT_ID();
    INSERT INTO `Donor` (`Patient_ID`, `Hospital_ID`, `Donor_Status`, `Brain_Stem_Death_Cert_Ref`, `Brain_Stem_Death_Certified_At`)
    VALUES
        (@demo_pd2, @demo_h3, 'Recovery completed', 'DEMO-OD26-CERT-02', '2026-11-24 06:30:00');
    SET @demo_d2 = LAST_INSERT_ID();
    INSERT INTO `Donor` (`Patient_ID`, `Hospital_ID`, `Donor_Status`, `Brain_Stem_Death_Cert_Ref`, `Brain_Stem_Death_Certified_At`)
    VALUES
        (@demo_pd3, @demo_h5, 'Recovery completed', 'DEMO-OD26-CERT-03', '2026-11-25 06:30:00');
    SET @demo_d3 = LAST_INSERT_ID();
    INSERT INTO `Donor` (`Patient_ID`, `Hospital_ID`, `Donor_Status`, `Brain_Stem_Death_Cert_Ref`, `Brain_Stem_Death_Certified_At`)
    VALUES
        (@demo_pd4, @demo_h1, 'Recovery completed', 'DEMO-OD26-CERT-04', '2026-11-30 06:30:00');
    SET @demo_d4 = LAST_INSERT_ID();
    INSERT INTO `Donor` (`Patient_ID`, `Hospital_ID`, `Donor_Status`, `Brain_Stem_Death_Cert_Ref`, `Brain_Stem_Death_Certified_At`)
    VALUES
        (@demo_pd5, @demo_h5, 'Under monitoring', 'DEMO-OD26-CERT-05', '2026-11-30 06:30:00');
    SET @demo_d5 = LAST_INSERT_ID();
    INSERT INTO `Recipient` (`Patient_ID`, `Hospital_ID`, `Required_Organ`, `Waiting_List_Status`, `Registration_Date`)
    VALUES
        (@demo_pr1, @demo_h2, 'Kidney', 'Transplanted', '2026-02-12');
    SET @demo_r1 = LAST_INSERT_ID();
    INSERT INTO `Recipient` (`Patient_ID`, `Hospital_ID`, `Required_Organ`, `Waiting_List_Status`, `Registration_Date`)
    VALUES
        (@demo_pr2, @demo_h2, 'Liver', 'Transplanted', '2026-03-12');
    SET @demo_r2 = LAST_INSERT_ID();
    INSERT INTO `Recipient` (`Patient_ID`, `Hospital_ID`, `Required_Organ`, `Waiting_List_Status`, `Registration_Date`)
    VALUES
        (@demo_pr3, @demo_h4, 'Kidney', 'Transplanted', '2026-04-12');
    SET @demo_r3 = LAST_INSERT_ID();
    INSERT INTO `Recipient` (`Patient_ID`, `Hospital_ID`, `Required_Organ`, `Waiting_List_Status`, `Registration_Date`)
    VALUES
        (@demo_pr4, @demo_h6, 'Kidney', 'Transplanted', '2026-05-12');
    SET @demo_r4 = LAST_INSERT_ID();
    INSERT INTO `Recipient` (`Patient_ID`, `Hospital_ID`, `Required_Organ`, `Waiting_List_Status`, `Registration_Date`)
    VALUES
        (@demo_pr5, @demo_h2, 'Kidney', 'Allocated', '2026-06-12');
    SET @demo_r5 = LAST_INSERT_ID();
    INSERT INTO `Recipient` (`Patient_ID`, `Hospital_ID`, `Required_Organ`, `Waiting_List_Status`, `Registration_Date`)
    VALUES
        (@demo_pr6, @demo_h6, 'Liver', 'Waiting', '2026-07-12');
    SET @demo_r6 = LAST_INSERT_ID();

    -- ABO and Rh history. Two dated results for every patient.
    INSERT INTO `Blood_Group_Test` (`Patient_ID`, `Tested_At`, `ABO_Group`, `Rh_Factor`, `Lab_Reference`)
    VALUES
        (@demo_pd1, '2026-11-23 06:45:00', 'O', '+', 'DEMO-BG-1-1'),
        (@demo_pd1, '2026-11-23 07:50:00', 'O', '+', 'DEMO-BG-1-2'),
        (@demo_pd2, '2026-11-24 06:45:00', 'A', '+', 'DEMO-BG-2-1'),
        (@demo_pd2, '2026-11-24 07:50:00', 'A', '+', 'DEMO-BG-2-2'),
        (@demo_pd3, '2026-11-25 06:45:00', 'B', '+', 'DEMO-BG-3-1'),
        (@demo_pd3, '2026-11-25 07:50:00', 'B', '+', 'DEMO-BG-3-2'),
        (@demo_pd4, '2026-11-30 06:45:00', 'AB', '+', 'DEMO-BG-4-1'),
        (@demo_pd4, '2026-11-30 07:50:00', 'AB', '+', 'DEMO-BG-4-2'),
        (@demo_pd5, '2026-11-30 06:45:00', 'O', '-', 'DEMO-BG-5-1'),
        (@demo_pd5, '2026-11-30 07:50:00', 'O', '-', 'DEMO-BG-5-2'),
        (@demo_pr1, '2026-09-10 09:00:00', 'O', '+', 'DEMO-BG-6-1'),
        (@demo_pr1, '2026-11-20 09:00:00', 'O', '+', 'DEMO-BG-6-2'),
        (@demo_pr2, '2026-09-10 09:00:00', 'O', '+', 'DEMO-BG-7-1'),
        (@demo_pr2, '2026-11-20 09:00:00', 'O', '+', 'DEMO-BG-7-2'),
        (@demo_pr3, '2026-09-10 09:00:00', 'A', '+', 'DEMO-BG-8-1'),
        (@demo_pr3, '2026-11-20 09:00:00', 'A', '+', 'DEMO-BG-8-2'),
        (@demo_pr4, '2026-09-10 09:00:00', 'B', '+', 'DEMO-BG-9-1'),
        (@demo_pr4, '2026-11-20 09:00:00', 'B', '+', 'DEMO-BG-9-2'),
        (@demo_pr5, '2026-09-10 09:00:00', 'AB', '+', 'DEMO-BG-10-1'),
        (@demo_pr5, '2026-11-20 09:00:00', 'AB', '+', 'DEMO-BG-10-2'),
        (@demo_pr6, '2026-09-10 09:00:00', 'O', '-', 'DEMO-BG-11-1'),
        (@demo_pr6, '2026-11-20 09:00:00', 'O', '-', 'DEMO-BG-11-2');

    -- Every patient has one typing report. Recipients also have two dated antibody panels.
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pd1, '2026-11-23 07:00:00', '2026-11-23 10:00:00', 'DEMO-HLA-T-1', 'Molecular typing');
    SET @demo_type1 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pd2, '2026-11-24 07:00:00', '2026-11-24 10:00:00', 'DEMO-HLA-T-2', 'Molecular typing');
    SET @demo_type2 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pd3, '2026-11-25 07:00:00', '2026-11-25 10:00:00', 'DEMO-HLA-T-3', 'Molecular typing');
    SET @demo_type3 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pd4, '2026-11-30 07:00:00', '2026-11-30 10:00:00', 'DEMO-HLA-T-4', 'Molecular typing');
    SET @demo_type4 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pd5, '2026-11-30 07:00:00', '2026-11-30 10:00:00', 'DEMO-HLA-T-5', 'Molecular typing');
    SET @demo_type5 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr1, '2026-09-10 07:00:00', '2026-09-10 10:00:00', 'DEMO-HLA-T-6', 'Molecular typing');
    SET @demo_type6 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr1, '2026-09-11 08:00:00', '2026-09-11 15:00:00', 'DEMO-HLA-AB-5-1', 'Single-antigen bead assay');
    SET @demo_ab5_0 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr1, '2026-11-20 08:00:00', '2026-11-20 15:00:00', 'DEMO-HLA-AB-5-2', 'Single-antigen bead assay');
    SET @demo_ab5_1 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr2, '2026-09-10 07:00:00', '2026-09-10 10:00:00', 'DEMO-HLA-T-7', 'Molecular typing');
    SET @demo_type7 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr2, '2026-09-11 08:00:00', '2026-09-11 15:00:00', 'DEMO-HLA-AB-6-1', 'Single-antigen bead assay');
    SET @demo_ab6_0 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr2, '2026-11-20 08:00:00', '2026-11-20 15:00:00', 'DEMO-HLA-AB-6-2', 'Single-antigen bead assay');
    SET @demo_ab6_1 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr3, '2026-09-10 07:00:00', '2026-09-10 10:00:00', 'DEMO-HLA-T-8', 'Molecular typing');
    SET @demo_type8 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr3, '2026-09-11 08:00:00', '2026-09-11 15:00:00', 'DEMO-HLA-AB-7-1', 'Single-antigen bead assay');
    SET @demo_ab7_0 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr3, '2026-11-20 08:00:00', '2026-11-20 15:00:00', 'DEMO-HLA-AB-7-2', 'Single-antigen bead assay');
    SET @demo_ab7_1 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr4, '2026-09-10 07:00:00', '2026-09-10 10:00:00', 'DEMO-HLA-T-9', 'Molecular typing');
    SET @demo_type9 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr4, '2026-09-11 08:00:00', '2026-09-11 15:00:00', 'DEMO-HLA-AB-8-1', 'Single-antigen bead assay');
    SET @demo_ab8_0 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr4, '2026-11-20 08:00:00', '2026-11-20 15:00:00', 'DEMO-HLA-AB-8-2', 'Single-antigen bead assay');
    SET @demo_ab8_1 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr5, '2026-09-10 07:00:00', '2026-09-10 10:00:00', 'DEMO-HLA-T-10', 'Molecular typing');
    SET @demo_type10 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr5, '2026-09-11 08:00:00', '2026-09-11 15:00:00', 'DEMO-HLA-AB-9-1', 'Single-antigen bead assay');
    SET @demo_ab9_0 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr5, '2026-11-20 08:00:00', '2026-11-20 15:00:00', 'DEMO-HLA-AB-9-2', 'Single-antigen bead assay');
    SET @demo_ab9_1 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr6, '2026-09-10 07:00:00', '2026-09-10 10:00:00', 'DEMO-HLA-T-11', 'Molecular typing');
    SET @demo_type11 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr6, '2026-09-11 08:00:00', '2026-09-11 15:00:00', 'DEMO-HLA-AB-10-1', 'Single-antigen bead assay');
    SET @demo_ab10_0 = LAST_INSERT_ID();
    INSERT INTO `HLA_Test` (`Patient_ID`, `Sample_Collected_At`, `Reported_At`, `Lab_Reference`, `Test_Method`)
    VALUES
        (@demo_pr6, '2026-11-20 08:00:00', '2026-11-20 15:00:00', 'DEMO-HLA-AB-10-2', 'Single-antigen bead assay');
    SET @demo_ab10_1 = LAST_INSERT_ID();
    INSERT INTO `HLA_Typing_Result` (`HLA_Test_ID`, `HLA_Locus`, `Allele_Position`, `Reported_Allele`)
    VALUES
        (@demo_type1, 'HLA-A', 1, 'A*01:01'),
        (@demo_type1, 'HLA-A', 2, 'A*11:01'),
        (@demo_type1, 'HLA-B', 1, 'B*08:01'),
        (@demo_type1, 'HLA-B', 2, 'B*44:02'),
        (@demo_type1, 'HLA-DRB1', 1, 'DRB1*07:01'),
        (@demo_type1, 'HLA-DRB1', 2, 'DRB1*03:01'),
        (@demo_type2, 'HLA-A', 1, 'A*02:01'),
        (@demo_type2, 'HLA-A', 2, 'A*11:01'),
        (@demo_type2, 'HLA-B', 1, 'B*35:01'),
        (@demo_type2, 'HLA-B', 2, 'B*44:02'),
        (@demo_type2, 'HLA-DRB1', 1, 'DRB1*15:01'),
        (@demo_type2, 'HLA-DRB1', 2, 'DRB1*03:01'),
        (@demo_type3, 'HLA-A', 1, 'A*11:01'),
        (@demo_type3, 'HLA-A', 2, 'A*24:02'),
        (@demo_type3, 'HLA-B', 1, 'B*44:02'),
        (@demo_type3, 'HLA-B', 2, 'B*07:02'),
        (@demo_type3, 'HLA-DRB1', 1, 'DRB1*03:01'),
        (@demo_type3, 'HLA-DRB1', 2, 'DRB1*04:01'),
        (@demo_type4, 'HLA-A', 1, 'A*24:02'),
        (@demo_type4, 'HLA-A', 2, 'A*02:01'),
        (@demo_type4, 'HLA-B', 1, 'B*07:02'),
        (@demo_type4, 'HLA-B', 2, 'B*35:01'),
        (@demo_type4, 'HLA-DRB1', 1, 'DRB1*04:01'),
        (@demo_type4, 'HLA-DRB1', 2, 'DRB1*15:01'),
        (@demo_type5, 'HLA-A', 1, 'A*01:01'),
        (@demo_type5, 'HLA-A', 2, 'A*02:01'),
        (@demo_type5, 'HLA-B', 1, 'B*08:01'),
        (@demo_type5, 'HLA-B', 2, 'B*35:01'),
        (@demo_type5, 'HLA-DRB1', 1, 'DRB1*07:01'),
        (@demo_type5, 'HLA-DRB1', 2, 'DRB1*15:01'),
        (@demo_type6, 'HLA-A', 1, 'A*02:01'),
        (@demo_type6, 'HLA-A', 2, 'A*11:01'),
        (@demo_type6, 'HLA-B', 1, 'B*35:01'),
        (@demo_type6, 'HLA-B', 2, 'B*44:02'),
        (@demo_type6, 'HLA-DRB1', 1, 'DRB1*15:01'),
        (@demo_type6, 'HLA-DRB1', 2, 'DRB1*03:01'),
        (@demo_type7, 'HLA-A', 1, 'A*11:01'),
        (@demo_type7, 'HLA-A', 2, 'A*01:01'),
        (@demo_type7, 'HLA-B', 1, 'B*44:02'),
        (@demo_type7, 'HLA-B', 2, 'B*08:01'),
        (@demo_type7, 'HLA-DRB1', 1, 'DRB1*03:01'),
        (@demo_type7, 'HLA-DRB1', 2, 'DRB1*07:01'),
        (@demo_type8, 'HLA-A', 1, 'A*24:02'),
        (@demo_type8, 'HLA-A', 2, 'A*01:01'),
        (@demo_type8, 'HLA-B', 1, 'B*07:02'),
        (@demo_type8, 'HLA-B', 2, 'B*08:01'),
        (@demo_type8, 'HLA-DRB1', 1, 'DRB1*04:01'),
        (@demo_type8, 'HLA-DRB1', 2, 'DRB1*07:01'),
        (@demo_type9, 'HLA-A', 1, 'A*01:01'),
        (@demo_type9, 'HLA-A', 2, 'A*02:01'),
        (@demo_type9, 'HLA-B', 1, 'B*08:01'),
        (@demo_type9, 'HLA-B', 2, 'B*35:01'),
        (@demo_type9, 'HLA-DRB1', 1, 'DRB1*07:01'),
        (@demo_type9, 'HLA-DRB1', 2, 'DRB1*15:01'),
        (@demo_type10, 'HLA-A', 1, 'A*02:01'),
        (@demo_type10, 'HLA-A', 2, 'A*24:02'),
        (@demo_type10, 'HLA-B', 1, 'B*35:01'),
        (@demo_type10, 'HLA-B', 2, 'B*07:02'),
        (@demo_type10, 'HLA-DRB1', 1, 'DRB1*15:01'),
        (@demo_type10, 'HLA-DRB1', 2, 'DRB1*04:01'),
        (@demo_type11, 'HLA-A', 1, 'A*11:01'),
        (@demo_type11, 'HLA-A', 2, 'A*24:02'),
        (@demo_type11, 'HLA-B', 1, 'B*44:02'),
        (@demo_type11, 'HLA-B', 2, 'B*07:02'),
        (@demo_type11, 'HLA-DRB1', 1, 'DRB1*03:01'),
        (@demo_type11, 'HLA-DRB1', 2, 'DRB1*04:01');
    INSERT INTO `HLA_Antibody_Result` (`HLA_Test_ID`, `Target_Antigen`, `Measurement_Name`, `Measured_Value`)
    VALUES
        (@demo_ab5_0, 'HLA-A2', 'MFI', 630),
        (@demo_ab5_0, 'HLA-B7', 'MFI', 1000),
        (@demo_ab5_1, 'HLA-A2', 'MFI', 710),
        (@demo_ab5_1, 'HLA-B7', 'MFI', 1080),
        (@demo_ab6_0, 'HLA-A2', 'MFI', 682),
        (@demo_ab6_0, 'HLA-B7', 'MFI', 1052),
        (@demo_ab6_1, 'HLA-A2', 'MFI', 617),
        (@demo_ab6_1, 'HLA-B7', 'MFI', 987),
        (@demo_ab7_0, 'HLA-A2', 'MFI', 734),
        (@demo_ab7_0, 'HLA-B7', 'MFI', 1104),
        (@demo_ab7_1, 'HLA-A2', 'MFI', 814),
        (@demo_ab7_1, 'HLA-B7', 'MFI', 1184),
        (@demo_ab8_0, 'HLA-A2', 'MFI', 786),
        (@demo_ab8_0, 'HLA-B7', 'MFI', 1156),
        (@demo_ab8_1, 'HLA-A2', 'MFI', 721),
        (@demo_ab8_1, 'HLA-B7', 'MFI', 1091),
        (@demo_ab9_0, 'HLA-A2', 'MFI', 838),
        (@demo_ab9_0, 'HLA-B7', 'MFI', 1208),
        (@demo_ab9_1, 'HLA-A2', 'MFI', 918),
        (@demo_ab9_1, 'HLA-B7', 'MFI', 1288),
        (@demo_ab10_0, 'HLA-A2', 'MFI', 890),
        (@demo_ab10_0, 'HLA-B7', 'MFI', 1260),
        (@demo_ab10_1, 'HLA-A2', 'MFI', 825),
        (@demo_ab10_1, 'HLA-B7', 'MFI', 1195);

    -- Three ICU observations per donor and two ward observations per recipient.
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd1, '2026-11-23 07:00:00', 'ICU observation at handover');
    SET @demo_log_pd1_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd1, '2026-11-23 08:00:00', 'Hourly ICU monitoring');
    SET @demo_log_pd1_2 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd1, '2026-11-23 09:00:00', 'Follow-up ICU observation');
    SET @demo_log_pd1_3 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd2, '2026-11-24 07:00:00', 'ICU observation at handover');
    SET @demo_log_pd2_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd2, '2026-11-24 08:00:00', 'Hourly ICU monitoring');
    SET @demo_log_pd2_2 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd2, '2026-11-24 09:00:00', 'Follow-up ICU observation');
    SET @demo_log_pd2_3 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd3, '2026-11-25 07:00:00', 'ICU observation at handover');
    SET @demo_log_pd3_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd3, '2026-11-25 08:00:00', 'Hourly ICU monitoring');
    SET @demo_log_pd3_2 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd3, '2026-11-25 09:00:00', 'Follow-up ICU observation');
    SET @demo_log_pd3_3 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd4, '2026-11-30 07:00:00', 'ICU observation at handover');
    SET @demo_log_pd4_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd4, '2026-11-30 08:00:00', 'Hourly ICU monitoring');
    SET @demo_log_pd4_2 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd4, '2026-11-30 09:00:00', 'Follow-up ICU observation');
    SET @demo_log_pd4_3 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd5, '2026-11-30 07:00:00', 'ICU observation at handover');
    SET @demo_log_pd5_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd5, '2026-11-30 08:00:00', 'Hourly ICU monitoring');
    SET @demo_log_pd5_2 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pd5, '2026-11-30 09:00:00', 'Follow-up ICU observation');
    SET @demo_log_pd5_3 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr1, '2026-11-20 09:00:00', 'Ward observation');
    SET @demo_log_pr1_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr1, '2026-11-20 14:00:00', 'Ward reassessment');
    SET @demo_log_pr1_2 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr2, '2026-11-20 09:00:00', 'Ward observation');
    SET @demo_log_pr2_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr2, '2026-11-20 14:00:00', 'Ward reassessment');
    SET @demo_log_pr2_2 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr3, '2026-11-20 09:00:00', 'Ward observation');
    SET @demo_log_pr3_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr3, '2026-11-20 14:00:00', 'Ward reassessment');
    SET @demo_log_pr3_2 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr4, '2026-11-20 09:00:00', 'Ward observation');
    SET @demo_log_pr4_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr4, '2026-11-20 14:00:00', 'Ward reassessment');
    SET @demo_log_pr4_2 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr5, '2026-11-20 09:00:00', 'Ward observation');
    SET @demo_log_pr5_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr5, '2026-11-20 14:00:00', 'Ward reassessment');
    SET @demo_log_pr5_2 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr6, '2026-11-20 09:00:00', 'Ward observation');
    SET @demo_log_pr6_1 = LAST_INSERT_ID();
    INSERT INTO `Donor_Vital_Log` (`Patient_ID`, `Recorded_At`, `Monitoring_Notes`)
    VALUES
        (@demo_pr6, '2026-11-20 14:00:00', 'Ward reassessment');
    SET @demo_log_pr6_2 = LAST_INSERT_ID();
    INSERT INTO `Vital_Reading` (`Log_ID`, `Vital_Type_ID`, `Measured_Value`)
    VALUES
        (@demo_log_pd1_1, @demo_sbp, 109),
        (@demo_log_pd1_1, @demo_dbp, 64),
        (@demo_log_pd1_1, @demo_map, 79),
        (@demo_log_pd1_1, @demo_hr, 70),
        (@demo_log_pd1_1, @demo_rr, 15),
        (@demo_log_pd1_1, @demo_spo2, 96),
        (@demo_log_pd1_1, @demo_temp, 36.3),
        (@demo_log_pd1_1, @demo_urine, 46),
        (@demo_log_pd1_1, @demo_etco2, 34),
        (@demo_log_pd1_1, @demo_cvp, 6),
        (@demo_log_pd1_2, @demo_sbp, 112),
        (@demo_log_pd1_2, @demo_dbp, 65),
        (@demo_log_pd1_2, @demo_map, 81),
        (@demo_log_pd1_2, @demo_hr, 72),
        (@demo_log_pd1_2, @demo_rr, 16),
        (@demo_log_pd1_2, @demo_spo2, 92),
        (@demo_log_pd1_2, @demo_temp, 36.4),
        (@demo_log_pd1_2, @demo_urine, 47),
        (@demo_log_pd1_2, @demo_etco2, 35),
        (@demo_log_pd1_2, @demo_cvp, 7),
        (@demo_log_pd1_3, @demo_sbp, 115),
        (@demo_log_pd1_3, @demo_dbp, 66),
        (@demo_log_pd1_3, @demo_map, 82),
        (@demo_log_pd1_3, @demo_hr, 74),
        (@demo_log_pd1_3, @demo_rr, 17),
        (@demo_log_pd1_3, @demo_spo2, 98),
        (@demo_log_pd1_3, @demo_temp, 36.5),
        (@demo_log_pd1_3, @demo_urine, 48),
        (@demo_log_pd1_3, @demo_etco2, 36),
        (@demo_log_pd1_3, @demo_cvp, 8),
        (@demo_log_pd2_1, @demo_sbp, 114),
        (@demo_log_pd2_1, @demo_dbp, 68),
        (@demo_log_pd2_1, @demo_map, 83),
        (@demo_log_pd2_1, @demo_hr, 74),
        (@demo_log_pd2_1, @demo_rr, 16),
        (@demo_log_pd2_1, @demo_spo2, 97),
        (@demo_log_pd2_1, @demo_temp, 36.4),
        (@demo_log_pd2_1, @demo_urine, 49),
        (@demo_log_pd2_1, @demo_etco2, 35),
        (@demo_log_pd2_1, @demo_cvp, 7),
        (@demo_log_pd2_2, @demo_sbp, 117),
        (@demo_log_pd2_2, @demo_dbp, 69),
        (@demo_log_pd2_2, @demo_map, 85),
        (@demo_log_pd2_2, @demo_hr, 76),
        (@demo_log_pd2_2, @demo_rr, 17),
        (@demo_log_pd2_2, @demo_spo2, 98),
        (@demo_log_pd2_2, @demo_temp, 36.5),
        (@demo_log_pd2_2, @demo_urine, 50),
        (@demo_log_pd2_2, @demo_etco2, 36),
        (@demo_log_pd2_2, @demo_cvp, 8);
    INSERT INTO `Vital_Reading` (`Log_ID`, `Vital_Type_ID`, `Measured_Value`)
    VALUES
        (@demo_log_pd2_3, @demo_sbp, 120),
        (@demo_log_pd2_3, @demo_dbp, 70),
        (@demo_log_pd2_3, @demo_map, 87),
        (@demo_log_pd2_3, @demo_hr, 78),
        (@demo_log_pd2_3, @demo_rr, 18),
        (@demo_log_pd2_3, @demo_spo2, 99),
        (@demo_log_pd2_3, @demo_temp, 36.6),
        (@demo_log_pd2_3, @demo_urine, 51),
        (@demo_log_pd2_3, @demo_etco2, 37),
        (@demo_log_pd2_3, @demo_cvp, 9),
        (@demo_log_pd3_1, @demo_sbp, 119),
        (@demo_log_pd3_1, @demo_dbp, 72),
        (@demo_log_pd3_1, @demo_map, 88),
        (@demo_log_pd3_1, @demo_hr, 78),
        (@demo_log_pd3_1, @demo_rr, 17),
        (@demo_log_pd3_1, @demo_spo2, 98),
        (@demo_log_pd3_1, @demo_temp, 36.5),
        (@demo_log_pd3_1, @demo_urine, 52),
        (@demo_log_pd3_1, @demo_etco2, 36),
        (@demo_log_pd3_1, @demo_cvp, 8),
        (@demo_log_pd3_2, @demo_sbp, 122),
        (@demo_log_pd3_2, @demo_dbp, 73),
        (@demo_log_pd3_2, @demo_map, 89),
        (@demo_log_pd3_2, @demo_hr, 80),
        (@demo_log_pd3_2, @demo_rr, 18),
        (@demo_log_pd3_2, @demo_spo2, 99),
        (@demo_log_pd3_2, @demo_temp, 36.6),
        (@demo_log_pd3_2, @demo_urine, 53),
        (@demo_log_pd3_2, @demo_etco2, 37),
        (@demo_log_pd3_2, @demo_cvp, 9),
        (@demo_log_pd3_3, @demo_sbp, 125),
        (@demo_log_pd3_3, @demo_dbp, 74),
        (@demo_log_pd3_3, @demo_map, 91),
        (@demo_log_pd3_3, @demo_hr, 82),
        (@demo_log_pd3_3, @demo_rr, 19),
        (@demo_log_pd3_3, @demo_spo2, 96),
        (@demo_log_pd3_3, @demo_temp, 36.7),
        (@demo_log_pd3_3, @demo_urine, 54),
        (@demo_log_pd3_3, @demo_etco2, 38),
        (@demo_log_pd3_3, @demo_cvp, 10),
        (@demo_log_pd4_1, @demo_sbp, 124),
        (@demo_log_pd4_1, @demo_dbp, 76),
        (@demo_log_pd4_1, @demo_map, 92),
        (@demo_log_pd4_1, @demo_hr, 82),
        (@demo_log_pd4_1, @demo_rr, 18),
        (@demo_log_pd4_1, @demo_spo2, 99),
        (@demo_log_pd4_1, @demo_temp, 36.6),
        (@demo_log_pd4_1, @demo_urine, 55),
        (@demo_log_pd4_1, @demo_etco2, 37),
        (@demo_log_pd4_1, @demo_cvp, 9);
    INSERT INTO `Vital_Reading` (`Log_ID`, `Vital_Type_ID`, `Measured_Value`)
    VALUES
        (@demo_log_pd4_2, @demo_sbp, 127),
        (@demo_log_pd4_2, @demo_dbp, 77),
        (@demo_log_pd4_2, @demo_map, 94),
        (@demo_log_pd4_2, @demo_hr, 84),
        (@demo_log_pd4_2, @demo_rr, 19),
        (@demo_log_pd4_2, @demo_spo2, 96),
        (@demo_log_pd4_2, @demo_temp, 36.7),
        (@demo_log_pd4_2, @demo_urine, 56),
        (@demo_log_pd4_2, @demo_etco2, 38),
        (@demo_log_pd4_2, @demo_cvp, 10),
        (@demo_log_pd4_3, @demo_sbp, 109),
        (@demo_log_pd4_3, @demo_dbp, 64),
        (@demo_log_pd4_3, @demo_map, 79),
        (@demo_log_pd4_3, @demo_hr, 86),
        (@demo_log_pd4_3, @demo_rr, 15),
        (@demo_log_pd4_3, @demo_spo2, 97),
        (@demo_log_pd4_3, @demo_temp, 36.8),
        (@demo_log_pd4_3, @demo_urine, 57),
        (@demo_log_pd4_3, @demo_etco2, 39),
        (@demo_log_pd4_3, @demo_cvp, 6),
        (@demo_log_pd5_1, @demo_sbp, 129),
        (@demo_log_pd5_1, @demo_dbp, 66),
        (@demo_log_pd5_1, @demo_map, 87),
        (@demo_log_pd5_1, @demo_hr, 86),
        (@demo_log_pd5_1, @demo_rr, 19),
        (@demo_log_pd5_1, @demo_spo2, 96),
        (@demo_log_pd5_1, @demo_temp, 36.7),
        (@demo_log_pd5_1, @demo_urine, 58),
        (@demo_log_pd5_1, @demo_etco2, 38),
        (@demo_log_pd5_1, @demo_cvp, 10),
        (@demo_log_pd5_2, @demo_sbp, 111),
        (@demo_log_pd5_2, @demo_dbp, 67),
        (@demo_log_pd5_2, @demo_map, 82),
        (@demo_log_pd5_2, @demo_hr, 88),
        (@demo_log_pd5_2, @demo_rr, 15),
        (@demo_log_pd5_2, @demo_spo2, 97),
        (@demo_log_pd5_2, @demo_temp, 36.8),
        (@demo_log_pd5_2, @demo_urine, 59),
        (@demo_log_pd5_2, @demo_etco2, 39),
        (@demo_log_pd5_2, @demo_cvp, 6),
        (@demo_log_pd5_3, @demo_sbp, 114),
        (@demo_log_pd5_3, @demo_dbp, 68),
        (@demo_log_pd5_3, @demo_map, 83),
        (@demo_log_pd5_3, @demo_hr, 90),
        (@demo_log_pd5_3, @demo_rr, 16),
        (@demo_log_pd5_3, @demo_spo2, 93),
        (@demo_log_pd5_3, @demo_temp, 36.9),
        (@demo_log_pd5_3, @demo_urine, 60),
        (@demo_log_pd5_3, @demo_etco2, 34),
        (@demo_log_pd5_3, @demo_cvp, 7);
    INSERT INTO `Vital_Reading` (`Log_ID`, `Vital_Type_ID`, `Measured_Value`)
    VALUES
        (@demo_log_pr1_1, @demo_sbp, 113),
        (@demo_log_pr1_1, @demo_dbp, 70),
        (@demo_log_pr1_1, @demo_map, 84),
        (@demo_log_pr1_1, @demo_hr, 90),
        (@demo_log_pr1_1, @demo_rr, 15),
        (@demo_log_pr1_1, @demo_spo2, 97),
        (@demo_log_pr1_1, @demo_temp, 36.8),
        (@demo_log_pr1_2, @demo_sbp, 116),
        (@demo_log_pr1_2, @demo_dbp, 71),
        (@demo_log_pr1_2, @demo_map, 86),
        (@demo_log_pr1_2, @demo_hr, 70),
        (@demo_log_pr1_2, @demo_rr, 16),
        (@demo_log_pr1_2, @demo_spo2, 98),
        (@demo_log_pr1_2, @demo_temp, 36.9),
        (@demo_log_pr2_1, @demo_sbp, 118),
        (@demo_log_pr2_1, @demo_dbp, 74),
        (@demo_log_pr2_1, @demo_map, 89),
        (@demo_log_pr2_1, @demo_hr, 72),
        (@demo_log_pr2_1, @demo_rr, 16),
        (@demo_log_pr2_1, @demo_spo2, 98),
        (@demo_log_pr2_1, @demo_temp, 36.9),
        (@demo_log_pr2_2, @demo_sbp, 121),
        (@demo_log_pr2_2, @demo_dbp, 75),
        (@demo_log_pr2_2, @demo_map, 90),
        (@demo_log_pr2_2, @demo_hr, 74),
        (@demo_log_pr2_2, @demo_rr, 17),
        (@demo_log_pr2_2, @demo_spo2, 99),
        (@demo_log_pr2_2, @demo_temp, 37),
        (@demo_log_pr3_1, @demo_sbp, 123),
        (@demo_log_pr3_1, @demo_dbp, 64),
        (@demo_log_pr3_1, @demo_map, 84),
        (@demo_log_pr3_1, @demo_hr, 76),
        (@demo_log_pr3_1, @demo_rr, 17),
        (@demo_log_pr3_1, @demo_spo2, 99),
        (@demo_log_pr3_1, @demo_temp, 37),
        (@demo_log_pr3_2, @demo_sbp, 126),
        (@demo_log_pr3_2, @demo_dbp, 65),
        (@demo_log_pr3_2, @demo_map, 85),
        (@demo_log_pr3_2, @demo_hr, 78),
        (@demo_log_pr3_2, @demo_rr, 18),
        (@demo_log_pr3_2, @demo_spo2, 96),
        (@demo_log_pr3_2, @demo_temp, 37.1),
        (@demo_log_pr4_1, @demo_sbp, 128),
        (@demo_log_pr4_1, @demo_dbp, 68),
        (@demo_log_pr4_1, @demo_map, 88),
        (@demo_log_pr4_1, @demo_hr, 80),
        (@demo_log_pr4_1, @demo_rr, 18),
        (@demo_log_pr4_1, @demo_spo2, 96),
        (@demo_log_pr4_1, @demo_temp, 37.1),
        (@demo_log_pr4_2, @demo_sbp, 110);
    INSERT INTO `Vital_Reading` (`Log_ID`, `Vital_Type_ID`, `Measured_Value`)
    VALUES
        (@demo_log_pr4_2, @demo_dbp, 69),
        (@demo_log_pr4_2, @demo_map, 83),
        (@demo_log_pr4_2, @demo_hr, 82),
        (@demo_log_pr4_2, @demo_rr, 19),
        (@demo_log_pr4_2, @demo_spo2, 97),
        (@demo_log_pr4_2, @demo_temp, 36.3),
        (@demo_log_pr5_1, @demo_sbp, 112),
        (@demo_log_pr5_1, @demo_dbp, 72),
        (@demo_log_pr5_1, @demo_map, 85),
        (@demo_log_pr5_1, @demo_hr, 84),
        (@demo_log_pr5_1, @demo_rr, 19),
        (@demo_log_pr5_1, @demo_spo2, 97),
        (@demo_log_pr5_1, @demo_temp, 36.3),
        (@demo_log_pr5_2, @demo_sbp, 115),
        (@demo_log_pr5_2, @demo_dbp, 73),
        (@demo_log_pr5_2, @demo_map, 87),
        (@demo_log_pr5_2, @demo_hr, 86),
        (@demo_log_pr5_2, @demo_rr, 15),
        (@demo_log_pr5_2, @demo_spo2, 98),
        (@demo_log_pr5_2, @demo_temp, 36.4),
        (@demo_log_pr6_1, @demo_sbp, 117),
        (@demo_log_pr6_1, @demo_dbp, 76),
        (@demo_log_pr6_1, @demo_map, 90),
        (@demo_log_pr6_1, @demo_hr, 88),
        (@demo_log_pr6_1, @demo_rr, 15),
        (@demo_log_pr6_1, @demo_spo2, 98),
        (@demo_log_pr6_1, @demo_temp, 36.4),
        (@demo_log_pr6_2, @demo_sbp, 120),
        (@demo_log_pr6_2, @demo_dbp, 77),
        (@demo_log_pr6_2, @demo_map, 91),
        (@demo_log_pr6_2, @demo_hr, 90),
        (@demo_log_pr6_2, @demo_rr, 16),
        (@demo_log_pr6_2, @demo_spo2, 99),
        (@demo_log_pr6_2, @demo_temp, 36.5);

    -- Alerts reference actual sessions. Consultant instructions are administrative examples.
    INSERT INTO `Monitoring_Alert` (`Log_ID`, `Alert_Description`, `Alert_Time`, `Alert_Status`)
    VALUES
        (@demo_log_pd1_2, 'Demo SpO2 review flag: recorded value 92%.', '2026-11-23 08:01:00', 'Closed'),
        (@demo_log_pd5_3, 'Demo SpO2 review flag: recorded value 93%.', '2026-11-30 09:01:00', 'Open');
    INSERT INTO `Management_Directive` (`Log_ID`, `Consultant_ID`, `Directive_Text`, `Created_At`)
    VALUES
        (@demo_log_pd1_2, @demo_c1, 'Document the repeat observation in the next monitoring session.', '2026-11-23 08:05:00'),
        (@demo_log_pd5_3, @demo_c5, 'Flag this observation for consultant review at handover.', '2026-11-30 09:05:00');

    -- Retrieval missions. Each visiting consultant travels to the donor hospital.
    INSERT INTO `Dispatch_Mission` (`Donor_ID`, `Assigned_Consultant_ID`, `Target_Hospital_ID`, `Dispatch_Time`, `Arrival_Time`, `Dispatch_Status`)
    VALUES
        (@demo_d1, @demo_c2, @demo_h1, '2026-11-23 09:15:00', '2026-11-23 10:05:00', 'Arrived'),
        (@demo_d2, @demo_c4, @demo_h3, '2026-11-24 09:15:00', '2026-11-24 10:05:00', 'Arrived'),
        (@demo_d3, @demo_c6, @demo_h5, '2026-11-25 09:15:00', '2026-11-25 10:05:00', 'Arrived'),
        (@demo_d4, @demo_c2, @demo_h1, '2026-11-30 09:15:00', '2026-11-30 10:05:00', 'Arrived'),
        (@demo_d5, @demo_c6, @demo_h5, '2026-11-30 09:15:00', NULL, 'En route');

    -- Five organs. Donor 1 contributed both a kidney and a liver.
    INSERT INTO `Organ_Inventory` (`Donor_ID`, `Organ_Type`, `Collection_Date`, `Expiry_Date`, `Organ_Status`)
    VALUES
        (@demo_d1, 'Kidney', '2026-11-23 11:00:00', '2026-11-23 19:00:00', 'Transplanted');
    SET @demo_o1 = LAST_INSERT_ID();
    INSERT INTO `Organ_Inventory` (`Donor_ID`, `Organ_Type`, `Collection_Date`, `Expiry_Date`, `Organ_Status`)
    VALUES
        (@demo_d1, 'Liver', '2026-11-23 11:15:00', '2026-11-23 19:00:00', 'Transplanted');
    SET @demo_o2 = LAST_INSERT_ID();
    INSERT INTO `Organ_Inventory` (`Donor_ID`, `Organ_Type`, `Collection_Date`, `Expiry_Date`, `Organ_Status`)
    VALUES
        (@demo_d2, 'Kidney', '2026-11-24 11:00:00', '2026-11-24 19:00:00', 'Transplanted');
    SET @demo_o3 = LAST_INSERT_ID();
    INSERT INTO `Organ_Inventory` (`Donor_ID`, `Organ_Type`, `Collection_Date`, `Expiry_Date`, `Organ_Status`)
    VALUES
        (@demo_d3, 'Kidney', '2026-11-25 11:00:00', '2026-11-25 19:00:00', 'Transplanted');
    SET @demo_o4 = LAST_INSERT_ID();
    INSERT INTO `Organ_Inventory` (`Donor_ID`, `Organ_Type`, `Collection_Date`, `Expiry_Date`, `Organ_Status`)
    VALUES
        (@demo_d4, 'Kidney', '2026-11-30 11:00:00', '2026-11-30 19:00:00', 'In transit');
    SET @demo_o5 = LAST_INSERT_ID();
    INSERT INTO `Organ_Transportation` (`Organ_ID`, `Source_Hospital_ID`, `Destination_Hospital_ID`, `Departure_Time`, `Arrival_Time`, `Transport_Status`)
    VALUES
        (@demo_o1, @demo_h1, @demo_h2, '2026-11-23 11:35:00', '2026-11-23 12:20:00', 'Delivered'),
        (@demo_o2, @demo_h1, @demo_h2, '2026-11-23 11:35:00', '2026-11-23 12:20:00', 'Delivered'),
        (@demo_o3, @demo_h3, @demo_h4, '2026-11-24 11:35:00', '2026-11-24 12:20:00', 'Delivered'),
        (@demo_o4, @demo_h5, @demo_h6, '2026-11-25 11:35:00', '2026-11-25 12:20:00', 'Delivered'),
        (@demo_o5, @demo_h1, @demo_h2, '2026-11-30 11:35:00', NULL, 'In transit');
    INSERT INTO `Transplant` (`Organ_ID`, `Recipient_ID`, `Transplant_Date`, `Transplant_Status`)
    VALUES
        (@demo_o1, @demo_r1, '2026-11-23 14:30:00', 'Completed'),
        (@demo_o2, @demo_r2, '2026-11-23 15:30:00', 'Completed'),
        (@demo_o3, @demo_r3, '2026-11-24 14:30:00', 'Completed'),
        (@demo_o4, @demo_r4, '2026-11-25 14:30:00', 'Completed');
COMMIT;
SELECT 'Loaded 5 donors, 6 recipients, 27 vital logs and 4 completed transplants.' AS Seed_Result;
END$$
DELIMITER ;

CALL seed_organ_donation_cases_20261201();
DROP PROCEDURE seed_organ_donation_cases_20261201;

-- Current row counts include any records you entered before loading this file.
SELECT 'User' AS Table_Name, COUNT(*) AS Total_Rows FROM `User`
UNION ALL
SELECT 'Hospital' AS Table_Name, COUNT(*) AS Total_Rows FROM `Hospital`
UNION ALL
SELECT 'Specialization' AS Table_Name, COUNT(*) AS Total_Rows FROM `Specialization`
UNION ALL
SELECT 'Vital_Type' AS Table_Name, COUNT(*) AS Total_Rows FROM `Vital_Type`
UNION ALL
SELECT 'Consultant' AS Table_Name, COUNT(*) AS Total_Rows FROM `Consultant`
UNION ALL
SELECT 'Consultant_Specialization' AS Table_Name, COUNT(*) AS Total_Rows FROM `Consultant_Specialization`
UNION ALL
SELECT 'Patient' AS Table_Name, COUNT(*) AS Total_Rows FROM `Patient`
UNION ALL
SELECT 'Donor' AS Table_Name, COUNT(*) AS Total_Rows FROM `Donor`
UNION ALL
SELECT 'Recipient' AS Table_Name, COUNT(*) AS Total_Rows FROM `Recipient`
UNION ALL
SELECT 'Blood_Group_Test' AS Table_Name, COUNT(*) AS Total_Rows FROM `Blood_Group_Test`
UNION ALL
SELECT 'HLA_Test' AS Table_Name, COUNT(*) AS Total_Rows FROM `HLA_Test`
UNION ALL
SELECT 'HLA_Typing_Result' AS Table_Name, COUNT(*) AS Total_Rows FROM `HLA_Typing_Result`
UNION ALL
SELECT 'HLA_Antibody_Result' AS Table_Name, COUNT(*) AS Total_Rows FROM `HLA_Antibody_Result`
UNION ALL
SELECT 'Donor_Vital_Log' AS Table_Name, COUNT(*) AS Total_Rows FROM `Donor_Vital_Log`
UNION ALL
SELECT 'Vital_Reading' AS Table_Name, COUNT(*) AS Total_Rows FROM `Vital_Reading`
UNION ALL
SELECT 'Monitoring_Alert' AS Table_Name, COUNT(*) AS Total_Rows FROM `Monitoring_Alert`
UNION ALL
SELECT 'Management_Directive' AS Table_Name, COUNT(*) AS Total_Rows FROM `Management_Directive`
UNION ALL
SELECT 'Dispatch_Mission' AS Table_Name, COUNT(*) AS Total_Rows FROM `Dispatch_Mission`
UNION ALL
SELECT 'Organ_Inventory' AS Table_Name, COUNT(*) AS Total_Rows FROM `Organ_Inventory`
UNION ALL
SELECT 'Organ_Transportation' AS Table_Name, COUNT(*) AS Total_Rows FROM `Organ_Transportation`
UNION ALL
SELECT 'Transplant' AS Table_Name, COUNT(*) AS Total_Rows FROM `Transplant`
ORDER BY Table_Name;
