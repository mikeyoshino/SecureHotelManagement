using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialDatabaseAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema("auth");
            migrationBuilder.EnsureSchema("rooms");

            // Roles are cluster-wide. Both local databases use the same logins.
            migrationBuilder.Sql("""
                DO $access$
                DECLARE
                    login_name text;
                BEGIN
                    IF current_database() NOT IN ('hotel', 'hotel_test') THEN
                        RAISE EXCEPTION 'Unexpected development database';
                    END IF;
                    FOREACH login_name IN ARRAY ARRAY['sm_migrate', 'sm_identity', 'sm_hotel', 'sm_observer']
                    LOOP
                        CONTINUE WHEN login_name = 'sm_observer' AND current_database() <> 'hotel_test';
                        IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = login_name) THEN
                            EXECUTE format('CREATE ROLE %I LOGIN NOSUPERUSER NOBYPASSRLS PASSWORD %L',
                                login_name, current_setting('provision.' || login_name));
                        ELSIF EXISTS (SELECT FROM pg_roles WHERE rolname = login_name
                                      AND (rolsuper OR rolbypassrls OR NOT rolcanlogin)) THEN
                            RAISE EXCEPTION 'Unexpected privileges for %', login_name;
                        END IF;
                    END LOOP;

                    EXECUTE format('REVOKE ALL ON DATABASE %I FROM PUBLIC', current_database());
                    EXECUTE format('GRANT CONNECT ON DATABASE %I TO sm_migrate, sm_identity, sm_hotel',
                                   current_database());
                    IF current_database() = 'hotel_test' THEN
                        GRANT CONNECT ON DATABASE hotel_test TO sm_observer;
                        GRANT USAGE ON SCHEMA rooms TO sm_observer;
                    END IF;
                END $access$;

                REVOKE ALL ON SCHEMA public FROM PUBLIC;
                ALTER SCHEMA auth OWNER TO sm_migrate;
                ALTER SCHEMA rooms OWNER TO sm_migrate;
                GRANT USAGE ON SCHEMA auth TO sm_identity;
                GRANT USAGE ON SCHEMA rooms TO sm_hotel;
                ALTER DEFAULT PRIVILEGES FOR ROLE sm_migrate IN SCHEMA auth
                    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO sm_identity;
                ALTER DEFAULT PRIVILEGES FOR ROLE sm_migrate IN SCHEMA auth
                    GRANT USAGE, SELECT ON SEQUENCES TO sm_identity;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("Roles and schemas may predate this migration or serve another database.");
        }
    }
}
