using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace HostelHub.Helpers
{
    // Saare database kaam yahin se hote hain (ADO.NET: connected + disconnected dono model)
    public static class Db
    {
        public static SqlConnection GetConnection()
        {
            string cs = ConfigurationManager.ConnectionStrings["HostelHubDb"].ConnectionString;
            return new SqlConnection(cs);
        }

        // Parameter banane ka chhota helper (null ko DBNull bana deta hai)
        public static SqlParameter P(string name, object value)
        {
            return new SqlParameter(name, value == null ? DBNull.Value : value);
        }

        // Disconnected model: SqlDataAdapter + DataTable
        public static DataTable Table(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddParams(cmd, ps);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        // Pehli row (ya null)
        public static DataRow Row(string sql, params SqlParameter[] ps)
        {
            DataTable dt = Table(sql, ps);
            return dt.Rows.Count == 0 ? null : dt.Rows[0];
        }

        // Connected model: INSERT / UPDATE / DELETE
        public static int Execute(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddParams(cmd, ps);
                con.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        // Ek single value (COUNT, SCOPE_IDENTITY ...)
        public static object Scalar(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection con = GetConnection())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddParams(cmd, ps);
                con.Open();
                return cmd.ExecuteScalar();
            }
        }

        public static int ScalarInt(string sql, params SqlParameter[] ps)
        {
            object v = Scalar(sql, ps);
            if (v == null || v == DBNull.Value) return 0;
            return Convert.ToInt32(v);
        }

        // Transaction ke andar command banane ke liye
        public static SqlCommand Cmd(SqlConnection con, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            SqlCommand cmd = new SqlCommand(sql, con, tx);
            AddParams(cmd, ps);
            return cmd;
        }

        private static void AddParams(SqlCommand cmd, SqlParameter[] ps)
        {
            if (ps == null) return;
            foreach (SqlParameter p in ps) cmd.Parameters.Add(p);
        }

        // DataRow se safe values nikalne ke liye
        public static string Str(DataRow r, string col)
        {
            if (r == null || r[col] == DBNull.Value) return "";
            return Convert.ToString(r[col]);
        }

        public static int Int(DataRow r, string col)
        {
            if (r == null || r[col] == DBNull.Value) return 0;
            return Convert.ToInt32(r[col]);
        }
    }
}
