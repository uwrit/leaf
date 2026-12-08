#!/usr/bin/env bash
# Starts the integration test databases, loads the test data, and builds LeafDB.
#
#   src/server/IntegrationTests/setup.sh
#
# Writes the connection strings to src/server/IntegrationTests/.env (not committed),
# and to $GITHUB_ENV when run in GitHub Actions. Safe to re-run.
set -euo pipefail

cd "$(dirname "$0")"

PW='Leaf_IT_Passw0rd' # matches docker-compose.yml; local test containers only

compose() { docker compose -f docker-compose.yml "$@"; }

echo "==> Starting databases (first run pulls images and can take a few minutes)"
compose up -d --wait

echo "==> SQL Server: clinical test data"
compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P "$PW" \
    -i /seed/sqlserver.sql

echo "==> SQL Server: LeafDB from src/db/build"
compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P "$PW" -Q \
    "IF DB_ID('LeafDB') IS NOT NULL BEGIN ALTER DATABASE LeafDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE LeafDB; END"
compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P "$PW" \
    -i /leafdb/LeafDB.sql -o /dev/null
compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P "$PW" \
    -d LeafDB -i /leafdb/LeafDB.Init.sql -o /dev/null
compose exec -T sqlserver /opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P "$PW" \
    -i /seed/leafdb.sql

echo "==> PostgreSQL"
compose exec -T postgres psql -q -v ON_ERROR_STOP=1 -U leaf -d leaf_it -f /seed/postgresql.sql

echo "==> MySQL"
compose exec -T mysql sh -c 'MYSQL_PWD="$MYSQL_ROOT_PASSWORD" mysql -uroot leaf_it < /seed/mysql.sql'

echo "==> MariaDB"
compose exec -T mariadb sh -c 'MYSQL_PWD="$MARIADB_ROOT_PASSWORD" mariadb -uroot leaf_it < /seed/mysql.sql'

echo "==> Oracle"
compose exec -T oracle sqlplus -s -L "leaf/$PW@//localhost:1521/FREEPDB1" @/seed/oracle.sql

cat > .env <<EOF
LEAF_IT_SQLSERVER='Server=localhost,14330;Database=leaf_it;User Id=sa;Password=$PW'
LEAF_IT_LEAFDB='Server=localhost,14330;Database=LeafDB;User Id=sa;Password=$PW'
LEAF_IT_POSTGRESQL='Host=localhost;Port=54320;Database=leaf_it;Username=leaf;Password=$PW'
LEAF_IT_MYSQL='Server=localhost;Port=33306;Database=leaf_it;Uid=root;Pwd=$PW'
LEAF_IT_MARIADB='Server=localhost;Port=33307;Database=leaf_it;Uid=root;Pwd=$PW'
LEAF_IT_ORACLE='Data Source=//localhost:15210/FREEPDB1;User Id=leaf;Password=$PW'
EOF

if [[ -n "${GITHUB_ENV:-}" ]]; then
    sed "s/='\(.*\)'$/=\1/" .env >> "$GITHUB_ENV"
fi

echo "==> Ready. Connection strings are in $(pwd)/.env"
