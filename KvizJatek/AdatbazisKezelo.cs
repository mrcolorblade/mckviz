using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;

namespace KvizJatek
{
    public class AdatbazisKezelo
    {
        private readonly string _connectionString =
            @"Server=.\SQLEXPRESS;Database=KvizJatekDb;Trusted_Connection=True;TrustServerCertificate=True;";

        public void AdatbazisInicializalasa()
        {
            const string masterConnStr = @"Server=.\SQLEXPRESS;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
            using (var masterConn = new SqlConnection(masterConnStr))
            {
                masterConn.Open();
                const string createDbSql = "IF DB_ID(N'KvizJatekDb') IS NULL CREATE DATABASE KvizJatekDb;";
                using var cmd = new SqlCommand(createDbSql, masterConn);
                cmd.ExecuteNonQuery();
            }

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                const string initSql = @"
                    IF OBJECT_ID(N'dbo.Jatekosok', N'U') IS NULL
                    BEGIN
                        CREATE TABLE Jatekosok (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            Nev NVARCHAR(100) NOT NULL,
                            RegisztracioDatum DATETIME2 NOT NULL DEFAULT GETDATE()
                        );
                    END;

                    IF NOT EXISTS (SELECT 1 FROM Jatekosok)
                    BEGIN
                        INSERT INTO Jatekosok (Nev) VALUES (N'Névtelen');
                    END;

                    IF OBJECT_ID(N'dbo.Eredmenyek', N'U') IS NOT NULL AND COL_LENGTH('dbo.Eredmenyek', 'JatekosId') IS NULL
                    BEGIN
                        DROP TABLE dbo.Eredmenyek;
                    END;

                    IF OBJECT_ID(N'dbo.Eredmenyek', N'U') IS NULL
                    BEGIN
                        CREATE TABLE Eredmenyek (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            JatekosId INT NOT NULL CONSTRAINT FK_Eredmenyek_Jatekosok FOREIGN KEY REFERENCES Jatekosok(Id) ON DELETE CASCADE,
                            HelyesValaszokSzama INT NOT NULL,
                            Datum DATETIME2 NOT NULL DEFAULT GETDATE()
                        );
                    END;

                    IF OBJECT_ID(N'dbo.Kerdesek', N'U') IS NULL
                    BEGIN
                        CREATE TABLE Kerdesek (
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            KerdesSzoveg NVARCHAR(500) NOT NULL,
                            ValaszA NVARCHAR(200) NOT NULL,
                            ValaszB NVARCHAR(200) NOT NULL,
                            ValaszC NVARCHAR(200) NOT NULL,
                            ValaszD NVARCHAR(200) NOT NULL,
                            HelyesValasz CHAR(1) NOT NULL CHECK (HelyesValasz IN ('A', 'B', 'C', 'D')),
                            KepNev NVARCHAR(255) NULL
                        );
                    END;";

                using var cmd = new SqlCommand(initSql, conn);
                cmd.ExecuteNonQuery();
            }
        }

        //KÉRDÉSEK

        public List<Kerdes> KerdesekLekerese(bool keverve = false, string kereses = "")
        {
            var lista = new List<Kerdes>();
            bool vanKereses = !string.IsNullOrWhiteSpace(kereses);

            string sql = keverve
                ? "SELECT Id, KerdesSzoveg, ValaszA, ValaszB, ValaszC, ValaszD, HelyesValasz, KepNev FROM Kerdesek ORDER BY NEWID()"
                : vanKereses
                    ? "SELECT Id, KerdesSzoveg, ValaszA, ValaszB, ValaszC, ValaszD, HelyesValasz, KepNev FROM Kerdesek WHERE KerdesSzoveg LIKE @kereses ORDER BY Id DESC"
                    : "SELECT Id, KerdesSzoveg, ValaszA, ValaszB, ValaszC, ValaszD, HelyesValasz, KepNev FROM Kerdesek ORDER BY Id DESC";

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            if (vanKereses && !keverve)
            {
                cmd.Parameters.AddWithValue("@kereses", $"%{kereses.Trim()}%");
            }

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new Kerdes
                {
                    Id = reader.GetInt32(0),
                    KerdesSzoveg = reader.GetString(1),
                    ValaszA = reader.GetString(2),
                    ValaszB = reader.GetString(3),
                    ValaszC = reader.GetString(4),
                    ValaszD = reader.GetString(5),
                    HelyesValasz = reader.GetString(6),
                    KepNev = reader.IsDBNull(7) ? null : reader.GetString(7)
                });
            }
            return lista;
        }

        public void KerdesHozzaadasa(Kerdes kerdes)
        {
            const string sql = @"
                INSERT INTO Kerdesek (KerdesSzoveg, ValaszA, ValaszB, ValaszC, ValaszD, HelyesValasz, KepNev)
                VALUES (@szoveg, @a, @b, @c, @d, @helyes, @kep)";

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@szoveg", kerdes.KerdesSzoveg);
            cmd.Parameters.AddWithValue("@a", kerdes.ValaszA);
            cmd.Parameters.AddWithValue("@b", kerdes.ValaszB);
            cmd.Parameters.AddWithValue("@c", kerdes.ValaszC);
            cmd.Parameters.AddWithValue("@d", kerdes.ValaszD);
            cmd.Parameters.AddWithValue("@helyes", kerdes.HelyesValasz);
            cmd.Parameters.AddWithValue("@kep", string.IsNullOrWhiteSpace(kerdes.KepNev) ? DBNull.Value : kerdes.KepNev);
            cmd.ExecuteNonQuery();
        }

        public void KerdesModositasa(Kerdes kerdes)
        {
            const string sql = @"
                UPDATE Kerdesek
                SET KerdesSzoveg = @szoveg, ValaszA = @a, ValaszB = @b, ValaszC = @c, ValaszD = @d, HelyesValasz = @helyes, KepNev = @kep
                WHERE Id = @id";

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", kerdes.Id);
            cmd.Parameters.AddWithValue("@szoveg", kerdes.KerdesSzoveg);
            cmd.Parameters.AddWithValue("@a", kerdes.ValaszA);
            cmd.Parameters.AddWithValue("@b", kerdes.ValaszB);
            cmd.Parameters.AddWithValue("@c", kerdes.ValaszC);
            cmd.Parameters.AddWithValue("@d", kerdes.ValaszD);
            cmd.Parameters.AddWithValue("@helyes", kerdes.HelyesValasz);
            cmd.Parameters.AddWithValue("@kep", string.IsNullOrWhiteSpace(kerdes.KepNev) ? DBNull.Value : kerdes.KepNev);
            cmd.ExecuteNonQuery();
        }

        public void KerdesTorlese(int id)
        {
            const string sql = "DELETE FROM Kerdesek WHERE Id = @id";
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        //JÁTÉKOSOK

        public List<Jatekos> JatekosokLekerese(string kereses = "")
        {
            var lista = new List<Jatekos>();
            bool vanKereses = !string.IsNullOrWhiteSpace(kereses);

            string sql = vanKereses
                ? "SELECT Id, Nev, RegisztracioDatum FROM Jatekosok WHERE Nev LIKE @kereses ORDER BY Nev ASC"
                : "SELECT Id, Nev, RegisztracioDatum FROM Jatekosok ORDER BY Nev ASC";

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            if (vanKereses)
            {
                cmd.Parameters.AddWithValue("@kereses", $"%{kereses.Trim()}%");
            }

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new Jatekos
                {
                    Id = reader.GetInt32(0),
                    Nev = reader.GetString(1),
                    RegisztracioDatum = reader.GetDateTime(2)
                });
            }
            return lista;
        }

        public void JatekosHozzaadasa(Jatekos jatekos)
        {
            const string sql = "INSERT INTO Jatekosok (Nev) VALUES (@nev)";
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@nev", jatekos.Nev);
            cmd.ExecuteNonQuery();
        }

        public void JatekosModositasa(Jatekos jatekos)
        {
            const string sql = "UPDATE Jatekosok SET Nev = @nev WHERE Id = @id";
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", jatekos.Id);
            cmd.Parameters.AddWithValue("@nev", jatekos.Nev);
            cmd.ExecuteNonQuery();
        }

        public void JatekosTorlese(int id)
        {
            const string sql = "DELETE FROM Jatekosok WHERE Id = @id";
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        //EREDMÉNYEK

        public void EredmenyMenteseJatekbol(string jatekosNev, int helyesValaszokSzama)
        {
            string nev = string.IsNullOrWhiteSpace(jatekosNev) ? "Névtelen" : jatekosNev.Trim();
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            int jatekosId;
            const string findSql = "SELECT TOP 1 Id FROM Jatekosok WHERE Nev = @nev";
            using (var findCmd = new SqlCommand(findSql, conn))
            {
                findCmd.Parameters.AddWithValue("@nev", nev);
                var result = findCmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                {
                    jatekosId = Convert.ToInt32(result);
                }
                else
                {
                    const string insertPlayerSql = "INSERT INTO Jatekosok (Nev) OUTPUT INSERTED.Id VALUES (@nev)";
                    using var insCmd = new SqlCommand(insertPlayerSql, conn);
                    insCmd.Parameters.AddWithValue("@nev", nev);
                    jatekosId = Convert.ToInt32(insCmd.ExecuteScalar());
                }
            }

            const string insertScoreSql = "INSERT INTO Eredmenyek (JatekosId, HelyesValaszokSzama) VALUES (@jid, @pont)";
            using var scoreCmd = new SqlCommand(insertScoreSql, conn);
            scoreCmd.Parameters.AddWithValue("@jid", jatekosId);
            scoreCmd.Parameters.AddWithValue("@pont", helyesValaszokSzama);
            scoreCmd.ExecuteNonQuery();
        }

        public List<Eredmeny> EredmenyekLekerese(string kereses = "")
        {
            var lista = new List<Eredmeny>();
            bool vanKereses = !string.IsNullOrWhiteSpace(kereses);

            string sql = vanKereses
                ? @"SELECT e.Id, e.JatekosId, j.Nev, e.HelyesValaszokSzama, e.Datum
                    FROM Eredmenyek e
                    INNER JOIN Jatekosok j ON e.JatekosId = j.Id
                    WHERE j.Nev LIKE @kereses
                    ORDER BY e.HelyesValaszokSzama DESC, e.Datum DESC"
                : @"SELECT e.Id, e.JatekosId, j.Nev, e.HelyesValaszokSzama, e.Datum
                    FROM Eredmenyek e
                    INNER JOIN Jatekosok j ON e.JatekosId = j.Id
                    ORDER BY e.HelyesValaszokSzama DESC, e.Datum DESC";

            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            if (vanKereses)
            {
                cmd.Parameters.AddWithValue("@kereses", $"%{kereses.Trim()}%");
            }

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new Eredmeny
                {
                    Id = reader.GetInt32(0),
                    JatekosId = reader.GetInt32(1),
                    JatekosNev = reader.GetString(2),
                    HelyesValaszokSzama = reader.GetInt32(3),
                    Datum = reader.GetDateTime(4)
                });
            }
            return lista;
        }

        public void EredmenyHozzaadasa(int jatekosId, int helyesValaszokSzama)
        {
            const string sql = "INSERT INTO Eredmenyek (JatekosId, HelyesValaszokSzama) VALUES (@jid, @pont)";
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@jid", jatekosId);
            cmd.Parameters.AddWithValue("@pont", helyesValaszokSzama);
            cmd.ExecuteNonQuery();
        }

        public void EredmenyModositasa(int id, int jatekosId, int helyesValaszokSzama)
        {
            const string sql = "UPDATE Eredmenyek SET JatekosId = @jid, HelyesValaszokSzama = @pont WHERE Id = @id";
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@jid", jatekosId);
            cmd.Parameters.AddWithValue("@pont", helyesValaszokSzama);
            cmd.ExecuteNonQuery();
        }

        public void EredmenyTorlese(int id)
        {
            const string sql = "DELETE FROM Eredmenyek WHERE Id = @id";
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }
    }
}