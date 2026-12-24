using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BatchBuy.Migrations
{
    /// <inheritdoc />
    public partial class AddPostRegistrationOnboardingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "TaxNumber",
                table: "BusinessProfiles",
                type: "nvarchar(11)",
                maxLength: 11,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(11)",
                oldMaxLength: 11);

            migrationBuilder.AddColumn<string>(
                name: "IntendedProductGroups",
                table: "BusinessProfiles",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApartmentOrOfficeNo",
                table: "BusinessAddresses",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BuildingNumber",
                table: "BusinessAddresses",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Directions",
                table: "BusinessAddresses",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FullAddress",
                table: "BusinessAddresses",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Neighborhood",
                table: "BusinessAddresses",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecipientName",
                table: "BusinessAddresses",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecipientPhone",
                table: "BusinessAddresses",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FirstName",
                table: "AspNetUsers",
                type: "nvarchar(75)",
                maxLength: 75,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastName",
                table: "AspNetUsers",
                type: "nvarchar(75)",
                maxLength: 75,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OnboardingCompletedAtUtc",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OnboardingStatus",
                table: "AspNetUsers",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "NotStarted");

            migrationBuilder.AddColumn<string>(
                name: "ProfilePhotoFileName",
                table: "AspNetUsers",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegistrationIntent",
                table: "AspNetUsers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            // Backfill existing accounts (including Admin) as Completed so they are not
            // unexpectedly redirected to onboarding. New registrations explicitly start as NotStarted.
            migrationBuilder.Sql(
                "UPDATE AspNetUsers SET OnboardingStatus = N'Completed', OnboardingCompletedAtUtc = COALESCE(OnboardingCompletedAtUtc, CreatedAtUtc);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IntendedProductGroups",
                table: "BusinessProfiles");

            migrationBuilder.DropColumn(
                name: "ApartmentOrOfficeNo",
                table: "BusinessAddresses");

            migrationBuilder.DropColumn(
                name: "BuildingNumber",
                table: "BusinessAddresses");

            migrationBuilder.DropColumn(
                name: "Directions",
                table: "BusinessAddresses");

            migrationBuilder.DropColumn(
                name: "FullAddress",
                table: "BusinessAddresses");

            migrationBuilder.DropColumn(
                name: "Neighborhood",
                table: "BusinessAddresses");

            migrationBuilder.DropColumn(
                name: "RecipientName",
                table: "BusinessAddresses");

            migrationBuilder.DropColumn(
                name: "RecipientPhone",
                table: "BusinessAddresses");

            migrationBuilder.DropColumn(
                name: "FirstName",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LastName",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "OnboardingCompletedAtUtc",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "OnboardingStatus",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ProfilePhotoFileName",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "RegistrationIntent",
                table: "AspNetUsers");

            migrationBuilder.AlterColumn<string>(
                name: "TaxNumber",
                table: "BusinessProfiles",
                type: "nvarchar(11)",
                maxLength: 11,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(11)",
                oldMaxLength: 11,
                oldNullable: true);
        }
    }
}
