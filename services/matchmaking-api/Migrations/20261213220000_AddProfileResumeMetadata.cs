using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MatchMaking.Api.Migrations
{
    public partial class AddProfileResumeMetadata : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ResumeBlobName",
                table: "profiles",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResumeFileName",
                table: "profiles",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResumeContentType",
                table: "profiles",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ResumeSize",
                table: "profiles",
                type: "bigint",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "ResumeBlobName", table: "profiles");
            migrationBuilder.DropColumn(name: "ResumeFileName", table: "profiles");
            migrationBuilder.DropColumn(name: "ResumeContentType", table: "profiles");
            migrationBuilder.DropColumn(name: "ResumeSize", table: "profiles");
        }
    }
}
