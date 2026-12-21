# Pasha Lab & Faseeh Lab — Client User & Setup Guide

Welcome to the **Clinical Laboratory Management & Reporting Software** (**Pasha Lab Pro**, **Pasha Lab Health**, **Faseeh Lab Pro**, and **Faseeh Lab Health**).  
This guide is written for laboratory staff, receptionists, and administrators. No programming or technical background is required.

---

## 1. Available Editions & Setup Files

Each edition has its own installer, installation folder, and desktop shortcut so multiple editions can be installed on the same computer without interfering with each other:

| Software Name | Setup Installer File | Default Install Folder | Included Tests |
| :--- | :--- | :--- | :--- |
| **Pasha Lab Pro** | `PashaLabPro_Setup.exe` | `C:\PashaLabPro` | All clinical tests (Pasha Lab letterhead) |
| **Pasha Lab Health** | `PashaLabHealth_Setup.exe` | `C:\PashaLabHealth` | 29 selected health tests (Pasha Lab letterhead) |
| **Faseeh Lab Pro** | `FaseehLabPro_Setup.exe` | `C:\FaseehLabPro` | All clinical tests (Faseeh Lab letterhead) |
| **Faseeh Lab Health** | `FaseehLabHealth_Setup.exe` | `C:\FaseehLabHealth` | 29 selected health tests (Faseeh Lab letterhead) |

- **`README_CLIENT.md`** — This user guide.
- *(If your administrator also provided `PashaLab_Activator.exe`, keep it handy for offline license activation.)*

---

## 2. How to Install

1. Double-click your edition's setup file (e.g., **`PashaLabPro_Setup.exe`** or **`FaseehLabHealth_Setup.exe`**).
2. Keep the recommended destination folder (for example, `C:\PashaLabPro` or `C:\FaseehLabHealth`).
3. Keep **Create Desktop Shortcut** checked so you can open the software directly from your Desktop.
4. Click **Install**.
5. Wait a few seconds until **Setup Completed Successfully** appears, then click **Finish** to launch the software.

> **Upgrading an Existing Installation?**  
> Running the installer over your existing folder automatically **preserves all saved patient records, orders, and lab test history** (`patholab.db`). Your data will never be erased during an update.

---

## 3. Activating Your Computer (One-Time License Step)

Each installed software edition requires its own one-time offline activation before first use (internet connection is not required):

1. Open the installed software (for example, **Pasha Lab Pro** or **Faseeh Lab Health**).
2. On the **Workstation Activation** screen, check the **Software Edition** shown at the top and click **Copy ID** (format: `PLAB-XXXX-XXXX-XXXX`).
3. Send both your **Machine ID** and your **Software Edition** to your developer/administrator (e.g., via WhatsApp).
4. Paste the **Activation Key** you receive (format: `ACT-XXXX-XXXX-XXXX-XXXX`) into the activation box and click **Activate Software**.
   - *(Alternatively, if using `PashaLab_Activator.exe`, select the matching **Target Software Edition** from the dropdown first, paste the key, and click **Activate Workstation License**.)*
5. Once activated, the license stays permanently saved for that edition on your computer—even if you reinstall or update later.

> **Installing More Than One Edition on the Same PC?**  
> Each edition (**Pasha Lab Pro**, **Pasha Lab Health**, **Faseeh Lab Pro**, **Faseeh Lab Health**) has its own separate key and must be activated individually.

---

## 4. First-Time Sign In

Use either of the default accounts to sign in for the first time:

| Role | Username | Default Password | Capabilities |
| :--- | :--- | :--- | :--- |
| **Administrator** | `admin` | `admin123` | Full access: patients, test orders, receipts, test catalog, Excel export, lab settings, and user accounts |
| **Lab Operator** | `employee` | `employee123` | Daily operations: patient registration, entering test results, generating reports and receipts |

> **Important Security Tip:** After signing in as `admin`, open **Lab Settings & Users** from the left menu and change the default passwords.

---

## 5. Daily Workflow at a Glance

1. **Patients Registry**
   - Register a new patient or search existing patients by Patient ID, name, phone number, or CNIC.
   - Enter age using Years (`Y`), Months (`M`), Days (`D`), or Hours (`H`).
   - Titles and special formats (`.` and `/`, such as `Mr.`, `Mrs.`, `S/O`, `W/O`) are supported directly in the name box.
2. **New Test Order & Result Entry**
   - Select the patient, verify **Referred By**, search and add laboratory tests, and enter parameter results.
   - Smart dropdown memory remembers up to 10 recent entries for results, units, normal ranges, parameters, and flags (plus quick reference-range suggestions for numeric tests).
   - Automatic flagging highlights abnormal values (`[HIGH]`, `[LOW]`, or custom rules) and fills unit & normal range columns.
   - Add **Report Remarks / Clinical Advice** (with quick standard notes) if needed.
   - Click **Save Results**, then export or print using:
     - **With Letterhead** — Plain white A4 paper (includes your lab's full header and footer).
     - **Without Letterhead** — Pre-printed clinic letterhead stationery (automatically aligns inside your pre-printed header/footer space).
3. **Generate Receipt**
   - Print clean patient billing receipts (**With Letterhead** or **Without Letterhead**) including order breakdown, totals, and verification QR code.
4. **Custom Test Builder & Lab Settings**
   - Administrators can add, reorder (position-aware), or customize tests, normal ranges, and rates, configure printer preferences, or export data to Excel.

---

## 6. Recommended Printer Settings (HP LaserJet 1320 PCL 5 Ready)

The software comes pre-configured with optimal monochrome laser print defaults tailored for **HP LaserJet 1320 PCL 5** and standard clinic printers:
- **Paper Size:** `A4`
- **Scale:** `Actual Size` (no shrinking or cropping)
- **Print Quality:** `600 DPI`
- **Color Mode:** `Black & White`
- **Coverage / Margins:** `Full-Page Coverage (Zero Margins / No Borders)`

If you want to customize printer model, paper size, scale, or color settings later, change them directly in the **Print or View** popup dialog and click **Save as Default**.

---

## 7. Data Safety & Backups

All patient records, test results, and custom test templates are stored locally in a single file inside your edition's installation folder:

- **`patholab.db`**

To back up your laboratory data:
1. Close the software.
2. Copy `patholab.db` from your installation folder (e.g., `C:\PashaLabPro\patholab.db`) to a USB flash drive or cloud backup folder regularly.

---

## 8. Troubleshooting

- **Activation key says Invalid?** Make sure the developer selected the **exact same Software Edition** (`Pasha Lab Pro`, `Pasha Lab Health`, `Faseeh Lab Pro`, or `Faseeh Lab Health`) in the Key Generator when generating your key.
- **Software asks for Activation again?** Ensure you did not replace your motherboard/Windows drive, or re-enter your key using the Activation screen or `PashaLab_Activator.exe`.
- **Report text looks clipped on physical paper?** Make sure your printer dialog uses **A4** paper and **Actual Size** (`100%`) rather than scaling down twice.
- **Need Support?** Contact **Software Support** (`0322-7821322`) and share your Workstation **Machine ID** and **Software Edition** if licensing help is needed.
