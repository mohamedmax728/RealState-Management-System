using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RMS.GrpcService.Migrations
{
    public partial class Initial : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "commitees",
                columns: table => new
                {
                    commitee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: true),
                    unit = table.Column<string>(type: "text", nullable: true),
                    position = table.Column<string>(type: "text", nullable: true),
                    contact_number = table.Column<string>(type: "text", nullable: true),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_commitees", x => x.commitee_id);
                });

            migrationBuilder.CreateTable(
                name: "facilitys",
                columns: table => new
                {
                    facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_facilitys", x => x.facility_id);
                });

            migrationBuilder.CreateTable(
                name: "guard_checkpoints",
                columns: table => new
                {
                    guard_checkpoint_id = table.Column<Guid>(type: "uuid", nullable: false),
                    checkpoint_id = table.Column<Guid>(type: "uuid", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    proof = table.Column<byte[]>(type: "bytea", nullable: true),
                    status = table.Column<bool>(type: "boolean", nullable: false),
                    check_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_guard_checkpoints", x => x.guard_checkpoint_id);
                });

            migrationBuilder.CreateTable(
                name: "inquirys",
                columns: table => new
                {
                    inquiry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    question = table.Column<string>(type: "text", nullable: true),
                    answer = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inquirys", x => x.inquiry_id);
                });

            migrationBuilder.CreateTable(
                name: "panics",
                columns: table => new
                {
                    panic_id = table.Column<Guid>(type: "uuid", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<string>(type: "text", nullable: true),
                    user = table.Column<Guid>(type: "uuid", nullable: false),
                    message = table.Column<string>(type: "text", nullable: true),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_panics", x => x.panic_id);
                });

            migrationBuilder.CreateTable(
                name: "parkings",
                columns: table => new
                {
                    parking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parking_number = table.Column<int>(type: "integer", nullable: false),
                    parking_name = table.Column<string>(type: "text", nullable: true),
                    visitor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    check_in_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    check_out_date_time = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_parkings", x => x.parking_id);
                });

            migrationBuilder.CreateTable(
                name: "residences",
                columns: table => new
                {
                    residence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    residence_type = table.Column<int>(type: "integer", nullable: false),
                    residence_name = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    office_number = table.Column<string>(type: "text", nullable: true),
                    email_address = table.Column<string>(type: "text", nullable: true),
                    address1 = table.Column<string>(type: "text", nullable: true),
                    address2 = table.Column<string>(type: "text", nullable: true),
                    city = table.Column<string>(type: "text", nullable: true),
                    state = table.Column<int>(type: "integer", nullable: false),
                    zip_code = table.Column<int>(type: "integer", nullable: false),
                    country = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    price = table.Column<double>(type: "double precision", nullable: false),
                    subscription_start = table.Column<string>(type: "text", nullable: true),
                    subscription_end = table.Column<string>(type: "text", nullable: true),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_residences", x => x.residence_id);
                });

            migrationBuilder.CreateTable(
                name: "announcements",
                columns: table => new
                {
                    announcement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    users = table.Column<string>(type: "text", nullable: true),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    announcement_type = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_announcements", x => x.announcement_id);
                    table.ForeignKey(
                        name: "fk_announcements_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                });

            migrationBuilder.CreateTable(
                name: "buildings",
                columns: table => new
                {
                    building_id = table.Column<Guid>(type: "uuid", nullable: false),
                    building_name = table.Column<string>(type: "text", nullable: true),
                    building_prefix = table.Column<string>(type: "text", nullable: true),
                    total_floor = table.Column<int>(type: "integer", nullable: false),
                    unit_per_floor = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    is_unit_created = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_buildings", x => x.building_id);
                    table.ForeignKey(
                        name: "fk_buildings_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                });

            migrationBuilder.CreateTable(
                name: "checkpoints",
                columns: table => new
                {
                    checkpoint_id = table.Column<Guid>(type: "uuid", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    title = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    file = table.Column<byte[]>(type: "bytea", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_checkpoints", x => x.checkpoint_id);
                    table.ForeignKey(
                        name: "fk_checkpoints_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                });

            migrationBuilder.CreateTable(
                name: "doc_banners",
                columns: table => new
                {
                    doc_banner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    doc_banner_type = table.Column<int>(type: "integer", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_doc_banners", x => x.doc_banner_id);
                    table.ForeignKey(
                        name: "fk_doc_banners_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                });

            migrationBuilder.CreateTable(
                name: "managements",
                columns: table => new
                {
                    management_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    office_number = table.Column<string>(type: "text", nullable: true),
                    email_address = table.Column<string>(type: "text", nullable: true),
                    address1 = table.Column<string>(type: "text", nullable: true),
                    address2 = table.Column<string>(type: "text", nullable: true),
                    city = table.Column<string>(type: "text", nullable: true),
                    state = table.Column<int>(type: "integer", nullable: false),
                    zip_code = table.Column<int>(type: "integer", nullable: false),
                    country = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_managements", x => x.management_id);
                    table.ForeignKey(
                        name: "fk_managements_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                });

            migrationBuilder.CreateTable(
                name: "residence_docs",
                columns: table => new
                {
                    residence_doc_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file = table.Column<byte[]>(type: "bytea", nullable: true),
                    file_type = table.Column<string>(type: "text", nullable: true),
                    file_name = table.Column<string>(type: "text", nullable: true),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_residence_docs", x => x.residence_doc_id);
                    table.ForeignKey(
                        name: "fk_residence_docs_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                });

            migrationBuilder.CreateTable(
                name: "residence_facilities",
                columns: table => new
                {
                    residence_facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: true),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_residence_facilities", x => x.residence_facility_id);
                    table.ForeignKey(
                        name: "fk_residence_facilities_facilitys_facility_id",
                        column: x => x.facility_id,
                        principalTable: "facilitys",
                        principalColumn: "facility_id");
                    table.ForeignKey(
                        name: "fk_residence_facilities_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                });

            migrationBuilder.CreateTable(
                name: "ser_providers",
                columns: table => new
                {
                    ser_provider_id = table.Column<Guid>(type: "uuid", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    company_name = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    price = table.Column<string>(type: "text", nullable: true),
                    natureofbusiness = table.Column<string>(type: "text", nullable: true),
                    link = table.Column<string>(type: "text", nullable: true),
                    logo = table.Column<byte[]>(type: "bytea", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ser_providers", x => x.ser_provider_id);
                    table.ForeignKey(
                        name: "fk_ser_providers_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                });

            migrationBuilder.CreateTable(
                name: "slots",
                columns: table => new
                {
                    slot_id = table.Column<Guid>(type: "uuid", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    slot_name = table.Column<string>(type: "text", nullable: true),
                    from = table.Column<string>(type: "text", nullable: true),
                    to = table.Column<string>(type: "text", nullable: true),
                    people = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_slots", x => x.slot_id);
                    table.ForeignKey(
                        name: "fk_slots_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    first_name = table.Column<string>(type: "text", nullable: true),
                    last_name = table.Column<string>(type: "text", nullable: true),
                    dob = table.Column<string>(type: "text", nullable: true),
                    email = table.Column<string>(type: "text", nullable: true),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    occupation = table.Column<string>(type: "text", nullable: true),
                    nationality = table.Column<int>(type: "integer", nullable: false),
                    gender = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    role = table.Column<int[]>(type: "integer[]", nullable: true),
                    nric = table.Column<string>(type: "text", nullable: true),
                    passport = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    profile_picture = table.Column<byte[]>(type: "bytea", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: true),
                    bank_name = table.Column<string>(type: "text", nullable: true),
                    account_number = table.Column<string>(type: "text", nullable: true),
                    account_holder_name = table.Column<string>(type: "text", nullable: true),
                    registered_ip = table.Column<string>(type: "text", nullable: true),
                    registered_host_name = table.Column<string>(type: "text", nullable: true),
                    last_login_ip = table.Column<string>(type: "text", nullable: true),
                    last_login = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    is_password_format = table.Column<int>(type: "integer", nullable: false),
                    last_password_updated = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    terms = table.Column<bool>(type: "boolean", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    modified_by = table.Column<Guid>(type: "uuid", nullable: false),
                    modified_ip = table.Column<string>(type: "text", nullable: true),
                    modified_host_name = table.Column<string>(type: "text", nullable: true),
                    modified_count = table.Column<int>(type: "integer", nullable: false),
                    parking_lot_no = table.Column<string>(type: "text", nullable: true),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.user_id);
                    table.ForeignKey(
                        name: "fk_users_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                });

            migrationBuilder.CreateTable(
                name: "announcement_docs",
                columns: table => new
                {
                    announcement_doc_id = table.Column<Guid>(type: "uuid", nullable: false),
                    announcement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    file = table.Column<byte[]>(type: "bytea", nullable: true),
                    file_type = table.Column<string>(type: "text", nullable: true),
                    file_name = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_announcement_docs", x => x.announcement_doc_id);
                    table.ForeignKey(
                        name: "fk_announcement_docs_announcements_announcement_id",
                        column: x => x.announcement_id,
                        principalTable: "announcements",
                        principalColumn: "announcement_id");
                });

            migrationBuilder.CreateTable(
                name: "doc_banner_docs",
                columns: table => new
                {
                    doc_banner_docs_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doc_banner_id = table.Column<Guid>(type: "uuid", nullable: true),
                    file = table.Column<byte[]>(type: "bytea", nullable: true),
                    file_type = table.Column<string>(type: "text", nullable: true),
                    file_name = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_doc_banner_docs", x => x.doc_banner_docs_id);
                    table.ForeignKey(
                        name: "fk_doc_banner_docs_doc_banners_doc_banner_id",
                        column: x => x.doc_banner_id,
                        principalTable: "doc_banners",
                        principalColumn: "doc_banner_id");
                });

            migrationBuilder.CreateTable(
                name: "management_docs",
                columns: table => new
                {
                    management_doc_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file = table.Column<byte[]>(type: "bytea", nullable: true),
                    file_type = table.Column<string>(type: "text", nullable: true),
                    file_name = table.Column<string>(type: "text", nullable: true),
                    management_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_management_docs", x => x.management_doc_id);
                    table.ForeignKey(
                        name: "fk_management_docs_managements_management_id",
                        column: x => x.management_id,
                        principalTable: "managements",
                        principalColumn: "management_id");
                });

            migrationBuilder.CreateTable(
                name: "accounts",
                columns: table => new
                {
                    accounts_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    fee_title = table.Column<string>(type: "text", nullable: true),
                    fees = table.Column<double>(type: "double precision", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    bill_for = table.Column<int>(type: "integer", nullable: false),
                    payment_status = table.Column<int>(type: "integer", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_accounts", x => x.accounts_id);
                    table.ForeignKey(
                        name: "fk_accounts_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                    table.ForeignKey(
                        name: "fk_accounts_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id");
                });

            migrationBuilder.CreateTable(
                name: "complaints",
                columns: table => new
                {
                    complaint_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    subject = table.Column<string>(type: "text", nullable: true),
                    message = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_complaints", x => x.complaint_id);
                    table.ForeignKey(
                        name: "fk_complaints_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                    table.ForeignKey(
                        name: "fk_complaints_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id");
                });

            migrationBuilder.CreateTable(
                name: "facility_bookings",
                columns: table => new
                {
                    facility_booking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    facility_id = table.Column<Guid>(type: "uuid", nullable: true),
                    date = table.Column<string>(type: "text", nullable: true),
                    remark = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_facility_bookings", x => x.facility_booking_id);
                    table.ForeignKey(
                        name: "fk_facility_bookings_facilitys_facility_id",
                        column: x => x.facility_id,
                        principalTable: "facilitys",
                        principalColumn: "facility_id");
                    table.ForeignKey(
                        name: "fk_facility_bookings_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                    table.ForeignKey(
                        name: "fk_facility_bookings_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id");
                });

            migrationBuilder.CreateTable(
                name: "otp_trackers",
                columns: table => new
                {
                    otp_tracker_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    code = table.Column<int>(type: "integer", nullable: false),
                    from_email = table.Column<string>(type: "text", nullable: true),
                    to_email = table.Column<string>(type: "text", nullable: true),
                    purpose = table.Column<int>(type: "integer", nullable: false),
                    is_send_by = table.Column<int>(type: "integer", nullable: false),
                    cc_list = table.Column<string>(type: "text", nullable: true),
                    is_send = table.Column<bool>(type: "boolean", nullable: false),
                    is_expired = table.Column<bool>(type: "boolean", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_updated = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    error = table.Column<string>(type: "text", nullable: true),
                    context = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_otp_trackers", x => x.otp_tracker_id);
                    table.ForeignKey(
                        name: "fk_otp_trackers_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id");
                });

            migrationBuilder.CreateTable(
                name: "technicians",
                columns: table => new
                {
                    technician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    technician_user_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    management_id = table.Column<Guid>(type: "uuid", nullable: true),
                    job_title = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    priorities = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    proof = table.Column<byte[]>(type: "bytea", nullable: true),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_technicians", x => x.technician_id);
                    table.ForeignKey(
                        name: "fk_technicians_managements_management_id",
                        column: x => x.management_id,
                        principalTable: "managements",
                        principalColumn: "management_id");
                    table.ForeignKey(
                        name: "fk_technicians_users_technician_user_user_id",
                        column: x => x.technician_user_user_id,
                        principalTable: "users",
                        principalColumn: "user_id");
                });

            migrationBuilder.CreateTable(
                name: "units",
                columns: table => new
                {
                    unit_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_prefix = table.Column<string>(type: "text", nullable: true),
                    unit_floor_number = table.Column<string>(type: "text", nullable: true),
                    unit_number = table.Column<string>(type: "text", nullable: true),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false),
                    unit_role = table.Column<int>(type: "integer", nullable: false),
                    unit_furnish_type = table.Column<int>(type: "integer", nullable: false),
                    unit_type = table.Column<int>(type: "integer", nullable: false),
                    lease_from = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    lease_to = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    unit_price = table.Column<double>(type: "double precision", nullable: false),
                    number_of_bed_room = table.Column<int>(type: "integer", nullable: false),
                    number_of_bathroom = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    unit_status = table.Column<int>(type: "integer", nullable: false),
                    unit_sold_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_created = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    date_modified = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    building_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    unit_tenant_role = table.Column<int>(type: "integer", nullable: false),
                    tenant = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_units", x => x.unit_id);
                    table.ForeignKey(
                        name: "fk_units_buildings_building_id",
                        column: x => x.building_id,
                        principalTable: "buildings",
                        principalColumn: "building_id");
                    table.ForeignKey(
                        name: "fk_units_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id");
                });

            migrationBuilder.CreateTable(
                name: "complaint_docs",
                columns: table => new
                {
                    complaint_doc_id = table.Column<Guid>(type: "uuid", nullable: false),
                    complaint_id = table.Column<Guid>(type: "uuid", nullable: true),
                    file = table.Column<byte[]>(type: "bytea", nullable: true),
                    file_type = table.Column<string>(type: "text", nullable: true),
                    file_name = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_complaint_docs", x => x.complaint_doc_id);
                    table.ForeignKey(
                        name: "fk_complaint_docs_complaints_complaint_id",
                        column: x => x.complaint_id,
                        principalTable: "complaints",
                        principalColumn: "complaint_id");
                });

            migrationBuilder.CreateTable(
                name: "add_tenants",
                columns: table => new
                {
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    unit_role = table.Column<int>(type: "integer", nullable: false),
                    tenant_start = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    tenant_end = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_add_tenants", x => x.tenant_id);
                    table.ForeignKey(
                        name: "fk_add_tenants_units_unit_id",
                        column: x => x.unit_id,
                        principalTable: "units",
                        principalColumn: "unit_id");
                    table.ForeignKey(
                        name: "fk_add_tenants_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id");
                });

            migrationBuilder.CreateTable(
                name: "unit_docs",
                columns: table => new
                {
                    unit_doc_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file = table.Column<byte[]>(type: "bytea", nullable: true),
                    file_type = table.Column<string>(type: "text", nullable: true),
                    file_name = table.Column<string>(type: "text", nullable: true),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_unit_docs", x => x.unit_doc_id);
                    table.ForeignKey(
                        name: "fk_unit_docs_units_unit_id",
                        column: x => x.unit_id,
                        principalTable: "units",
                        principalColumn: "unit_id");
                });

            migrationBuilder.CreateTable(
                name: "visitors",
                columns: table => new
                {
                    visitor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    residence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    unit_id = table.Column<Guid>(type: "uuid", nullable: true),
                    building_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "text", nullable: true),
                    ic_number = table.Column<string>(type: "text", nullable: true),
                    perpouse_of_visit = table.Column<int>(type: "integer", nullable: false),
                    visit_by = table.Column<int>(type: "integer", nullable: false),
                    vehicle_number = table.Column<string>(type: "text", nullable: true),
                    is_pre_visit = table.Column<bool>(type: "boolean", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    parking_id = table.Column<Guid>(type: "uuid", nullable: false),
                    check_in = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    check_out = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_visitors", x => x.visitor_id);
                    table.ForeignKey(
                        name: "fk_visitors_buildings_building_id",
                        column: x => x.building_id,
                        principalTable: "buildings",
                        principalColumn: "building_id");
                    table.ForeignKey(
                        name: "fk_visitors_residences_residence_id",
                        column: x => x.residence_id,
                        principalTable: "residences",
                        principalColumn: "residence_id");
                    table.ForeignKey(
                        name: "fk_visitors_units_unit_id",
                        column: x => x.unit_id,
                        principalTable: "units",
                        principalColumn: "unit_id");
                    table.ForeignKey(
                        name: "fk_visitors_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "user_id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_accounts_residence_id",
                table: "accounts",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_accounts_user_id",
                table: "accounts",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_add_tenants_unit_id",
                table: "add_tenants",
                column: "unit_id");

            migrationBuilder.CreateIndex(
                name: "ix_add_tenants_user_id",
                table: "add_tenants",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_announcement_docs_announcement_id",
                table: "announcement_docs",
                column: "announcement_id");

            migrationBuilder.CreateIndex(
                name: "ix_announcements_residence_id",
                table: "announcements",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_buildings_residence_id",
                table: "buildings",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_checkpoints_residence_id",
                table: "checkpoints",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_complaint_docs_complaint_id",
                table: "complaint_docs",
                column: "complaint_id");

            migrationBuilder.CreateIndex(
                name: "ix_complaints_residence_id",
                table: "complaints",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_complaints_user_id",
                table: "complaints",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_doc_banner_docs_doc_banner_id",
                table: "doc_banner_docs",
                column: "doc_banner_id");

            migrationBuilder.CreateIndex(
                name: "ix_doc_banners_residence_id",
                table: "doc_banners",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_facility_bookings_facility_id",
                table: "facility_bookings",
                column: "facility_id");

            migrationBuilder.CreateIndex(
                name: "ix_facility_bookings_residence_id",
                table: "facility_bookings",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_facility_bookings_user_id",
                table: "facility_bookings",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_management_docs_management_id",
                table: "management_docs",
                column: "management_id");

            migrationBuilder.CreateIndex(
                name: "ix_managements_residence_id",
                table: "managements",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_otp_trackers_user_id",
                table: "otp_trackers",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_residence_docs_residence_id",
                table: "residence_docs",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_residence_facilities_facility_id",
                table: "residence_facilities",
                column: "facility_id");

            migrationBuilder.CreateIndex(
                name: "ix_residence_facilities_residence_id",
                table: "residence_facilities",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_ser_providers_residence_id",
                table: "ser_providers",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_slots_residence_id",
                table: "slots",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_technicians_management_id",
                table: "technicians",
                column: "management_id");

            migrationBuilder.CreateIndex(
                name: "ix_technicians_technician_user_user_id",
                table: "technicians",
                column: "technician_user_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_unit_docs_unit_id",
                table: "unit_docs",
                column: "unit_id");

            migrationBuilder.CreateIndex(
                name: "ix_units_building_id",
                table: "units",
                column: "building_id");

            migrationBuilder.CreateIndex(
                name: "ix_units_user_id",
                table: "units",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_residence_id",
                table: "users",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_visitors_building_id",
                table: "visitors",
                column: "building_id");

            migrationBuilder.CreateIndex(
                name: "ix_visitors_residence_id",
                table: "visitors",
                column: "residence_id");

            migrationBuilder.CreateIndex(
                name: "ix_visitors_unit_id",
                table: "visitors",
                column: "unit_id");

            migrationBuilder.CreateIndex(
                name: "ix_visitors_user_id",
                table: "visitors",
                column: "user_id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "accounts");

            migrationBuilder.DropTable(
                name: "add_tenants");

            migrationBuilder.DropTable(
                name: "announcement_docs");

            migrationBuilder.DropTable(
                name: "checkpoints");

            migrationBuilder.DropTable(
                name: "commitees");

            migrationBuilder.DropTable(
                name: "complaint_docs");

            migrationBuilder.DropTable(
                name: "doc_banner_docs");

            migrationBuilder.DropTable(
                name: "facility_bookings");

            migrationBuilder.DropTable(
                name: "guard_checkpoints");

            migrationBuilder.DropTable(
                name: "inquirys");

            migrationBuilder.DropTable(
                name: "management_docs");

            migrationBuilder.DropTable(
                name: "otp_trackers");

            migrationBuilder.DropTable(
                name: "panics");

            migrationBuilder.DropTable(
                name: "parkings");

            migrationBuilder.DropTable(
                name: "residence_docs");

            migrationBuilder.DropTable(
                name: "residence_facilities");

            migrationBuilder.DropTable(
                name: "ser_providers");

            migrationBuilder.DropTable(
                name: "slots");

            migrationBuilder.DropTable(
                name: "technicians");

            migrationBuilder.DropTable(
                name: "unit_docs");

            migrationBuilder.DropTable(
                name: "visitors");

            migrationBuilder.DropTable(
                name: "announcements");

            migrationBuilder.DropTable(
                name: "complaints");

            migrationBuilder.DropTable(
                name: "doc_banners");

            migrationBuilder.DropTable(
                name: "facilitys");

            migrationBuilder.DropTable(
                name: "managements");

            migrationBuilder.DropTable(
                name: "units");

            migrationBuilder.DropTable(
                name: "buildings");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "residences");
        }
    }
}
