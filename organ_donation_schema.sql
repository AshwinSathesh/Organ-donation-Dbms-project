-- Organ Donation System | MySQL 8.0.16 or later
-- Run the entire file in MySQL Workbench using a fresh schema name.
CREATE DATABASE organ_donation_v2 CHARACTER SET utf8mb4;
USE organ_donation_v2;

CREATE TABLE `User` (
    User_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(80) NOT NULL UNIQUE,
    Password_Hash VARCHAR(255) NOT NULL,
    `Role` VARCHAR(40) NOT NULL,
    Is_Active BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE Hospital (
    Hospital_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Hospital_Name VARCHAR(150) NOT NULL,
    Hospital_Tier VARCHAR(30),
    City VARCHAR(80) NOT NULL,
    Contact_Number VARCHAR(25)
);

-- Shared identity for donor and recipient monitoring.
CREATE TABLE Patient (
    Patient_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Patient_Name VARCHAR(120) NOT NULL,
    Date_of_Birth DATE,
    Gender VARCHAR(30),
    Contact VARCHAR(25)
);

CREATE TABLE Donor (
    Donor_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Patient_ID INT UNSIGNED NOT NULL UNIQUE,
    Hospital_ID INT UNSIGNED NOT NULL,
    Donor_Status VARCHAR(40) NOT NULL DEFAULT 'Registered',
    Brain_Stem_Death_Cert_Ref VARCHAR(80) UNIQUE,
    Brain_Stem_Death_Certified_At DATETIME,
    FOREIGN KEY (Patient_ID) REFERENCES Patient(Patient_ID),
    FOREIGN KEY (Hospital_ID) REFERENCES Hospital(Hospital_ID)
);

CREATE TABLE Consultant (
    Consultant_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Consultant_Name VARCHAR(120) NOT NULL,
    Home_Hospital_ID INT UNSIGNED NOT NULL,
    Availability_Status VARCHAR(40) NOT NULL DEFAULT 'Available',
    FOREIGN KEY (Home_Hospital_ID) REFERENCES Hospital(Hospital_ID)
);

CREATE TABLE Specialization (
    Specialization_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Specialization_Name VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE Consultant_Specialization (
    Consultant_ID INT UNSIGNED NOT NULL,
    Specialization_ID INT UNSIGNED NOT NULL,
    PRIMARY KEY (Consultant_ID, Specialization_ID),
    FOREIGN KEY (Consultant_ID) REFERENCES Consultant(Consultant_ID),
    FOREIGN KEY (Specialization_ID) REFERENCES Specialization(Specialization_ID)
);

-- Each session can record multiple measurements for the same patient.
CREATE TABLE Donor_Vital_Log (
    Log_ID BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Patient_ID INT UNSIGNED NOT NULL,
    Recorded_At DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    Monitoring_Notes TEXT,
    INDEX idx_patient_vitals (Patient_ID, Recorded_At),
    FOREIGN KEY (Patient_ID) REFERENCES Patient(Patient_ID)
);

CREATE TABLE Vital_Type (
    Vital_Type_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Vital_Name VARCHAR(80) NOT NULL UNIQUE,
    Unit VARCHAR(30) NOT NULL
);

CREATE TABLE Vital_Reading (
    Log_ID BIGINT UNSIGNED NOT NULL,
    Vital_Type_ID INT UNSIGNED NOT NULL,
    Measured_Value DECIMAL(12,3) NOT NULL,
    PRIMARY KEY (Log_ID, Vital_Type_ID),
    FOREIGN KEY (Log_ID) REFERENCES Donor_Vital_Log(Log_ID),
    FOREIGN KEY (Vital_Type_ID) REFERENCES Vital_Type(Vital_Type_ID)
);

CREATE TABLE Management_Directive (
    Directive_ID BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Log_ID BIGINT UNSIGNED NOT NULL,
    Consultant_ID INT UNSIGNED NOT NULL,
    Directive_Text TEXT NOT NULL,
    Created_At DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (Log_ID) REFERENCES Donor_Vital_Log(Log_ID),
    FOREIGN KEY (Consultant_ID) REFERENCES Consultant(Consultant_ID)
);

CREATE TABLE Monitoring_Alert (
    Alert_ID BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Log_ID BIGINT UNSIGNED NOT NULL,
    Alert_Description VARCHAR(500) NOT NULL,
    Alert_Time DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    Alert_Status VARCHAR(30) NOT NULL DEFAULT 'Open',
    FOREIGN KEY (Log_ID) REFERENCES Donor_Vital_Log(Log_ID)
);

CREATE TABLE Dispatch_Mission (
    Mission_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Donor_ID INT UNSIGNED NOT NULL,
    Assigned_Consultant_ID INT UNSIGNED NOT NULL,
    Target_Hospital_ID INT UNSIGNED NOT NULL,
    Dispatch_Time DATETIME,
    Arrival_Time DATETIME,
    Dispatch_Status VARCHAR(30) NOT NULL DEFAULT 'Planned',
    FOREIGN KEY (Donor_ID) REFERENCES Donor(Donor_ID),
    FOREIGN KEY (Assigned_Consultant_ID) REFERENCES Consultant(Consultant_ID),
    FOREIGN KEY (Target_Hospital_ID) REFERENCES Hospital(Hospital_ID),
    CHECK (Arrival_Time IS NULL OR
           (Dispatch_Time IS NOT NULL AND Arrival_Time >= Dispatch_Time))
);

CREATE TABLE Recipient (
    Recipient_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Patient_ID INT UNSIGNED NOT NULL UNIQUE,
    Hospital_ID INT UNSIGNED NOT NULL,
    Required_Organ VARCHAR(60) NOT NULL,
    Waiting_List_Status VARCHAR(40) NOT NULL DEFAULT 'Waiting',
    Registration_Date DATE NOT NULL,
    FOREIGN KEY (Patient_ID) REFERENCES Patient(Patient_ID),
    FOREIGN KEY (Hospital_ID) REFERENCES Hospital(Hospital_ID)
);

CREATE TABLE Organ_Inventory (
    Organ_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Donor_ID INT UNSIGNED NOT NULL,
    Organ_Type VARCHAR(60) NOT NULL,
    Collection_Date DATETIME,
    Expiry_Date DATETIME,
    Organ_Status VARCHAR(40) NOT NULL DEFAULT 'Registered',
    FOREIGN KEY (Donor_ID) REFERENCES Donor(Donor_ID),
    CHECK (Expiry_Date IS NULL OR
           (Collection_Date IS NOT NULL AND Expiry_Date >= Collection_Date))
);

CREATE TABLE Organ_Transportation (
    Transport_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Organ_ID INT UNSIGNED NOT NULL,
    Source_Hospital_ID INT UNSIGNED NOT NULL,
    Destination_Hospital_ID INT UNSIGNED NOT NULL,
    Departure_Time DATETIME,
    Arrival_Time DATETIME,
    Transport_Status VARCHAR(30) NOT NULL DEFAULT 'Planned',
    FOREIGN KEY (Organ_ID) REFERENCES Organ_Inventory(Organ_ID),
    FOREIGN KEY (Source_Hospital_ID) REFERENCES Hospital(Hospital_ID),
    FOREIGN KEY (Destination_Hospital_ID) REFERENCES Hospital(Hospital_ID),
    CHECK (Source_Hospital_ID <> Destination_Hospital_ID),
    CHECK (Arrival_Time IS NULL OR
           (Departure_Time IS NOT NULL AND Arrival_Time >= Departure_Time))
);

CREATE TABLE Transplant (
    Transplant_ID INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Organ_ID INT UNSIGNED NOT NULL UNIQUE,
    Recipient_ID INT UNSIGNED NOT NULL,
    Transplant_Date DATETIME,
    Transplant_Status VARCHAR(40) NOT NULL,
    FOREIGN KEY (Organ_ID) REFERENCES Organ_Inventory(Organ_ID),
    FOREIGN KEY (Recipient_ID) REFERENCES Recipient(Recipient_ID)
);

-- Repeat blood group tests are stored as separate dated results.
CREATE TABLE Blood_Group_Test (
    Blood_Test_ID BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Patient_ID INT UNSIGNED NOT NULL,
    Tested_At DATETIME NOT NULL,
    ABO_Group ENUM('A', 'B', 'AB', 'O') NOT NULL,
    Rh_Factor ENUM('+', '-') NOT NULL,
    Lab_Reference VARCHAR(100),
    INDEX idx_patient_blood_test (Patient_ID, Tested_At),
    FOREIGN KEY (Patient_ID) REFERENCES Patient(Patient_ID)
);

CREATE TABLE HLA_Test (
    HLA_Test_ID BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    Patient_ID INT UNSIGNED NOT NULL,
    Sample_Collected_At DATETIME NOT NULL,
    Reported_At DATETIME,
    Lab_Reference VARCHAR(100),
    Test_Method VARCHAR(100),
    FOREIGN KEY (Patient_ID) REFERENCES Patient(Patient_ID),
    CHECK (Reported_At IS NULL OR Reported_At >= Sample_Collected_At)
);

CREATE TABLE HLA_Typing_Result (
    Typing_Result_ID BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    HLA_Test_ID BIGINT UNSIGNED NOT NULL,
    HLA_Locus VARCHAR(30) NOT NULL,
    Allele_Position TINYINT UNSIGNED NOT NULL,
    Reported_Allele VARCHAR(120) NOT NULL,
    UNIQUE (HLA_Test_ID, HLA_Locus, Allele_Position),
    FOREIGN KEY (HLA_Test_ID) REFERENCES HLA_Test(HLA_Test_ID),
    CHECK (Allele_Position IN (1, 2))
);

CREATE TABLE HLA_Antibody_Result (
    Antibody_Result_ID BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
    HLA_Test_ID BIGINT UNSIGNED NOT NULL,
    Target_Antigen VARCHAR(80) NOT NULL,
    Measurement_Name VARCHAR(60) NOT NULL,
    Measured_Value DECIMAL(12,3) NOT NULL,
    FOREIGN KEY (HLA_Test_ID) REFERENCES HLA_Test(HLA_Test_ID),
    CHECK (Measured_Value >= 0)
);

-- Add other numeric monitoring parameters here as needed.
INSERT INTO Vital_Type (Vital_Name, Unit) VALUES
    ('Systolic blood pressure', 'mmHg'),
    ('Diastolic blood pressure', 'mmHg'),
    ('Mean arterial pressure', 'mmHg'),
    ('Heart rate', 'beats/min'),
    ('Respiratory rate', 'breaths/min'),
    ('Oxygen saturation', '%'),
    ('Body temperature', 'deg C'),
    ('Urine output rate', 'mL/hour'),
    ('End-tidal carbon dioxide', 'mmHg'),
    ('Central venous pressure', 'mmHg');

SHOW TABLES;
