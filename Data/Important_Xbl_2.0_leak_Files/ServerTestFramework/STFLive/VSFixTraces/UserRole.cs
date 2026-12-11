using System;
using System.Runtime.InteropServices;

namespace STF.common.config
{
	[ComVisible(false)]
	public class UserRole : IUserRole
	{
		private string _rolename;
		private string _username;
		private string _domainname;
		private string _password;

		public string Name
		{
			get { return _rolename; }
			set { _rolename = value; }
		}

		public string FullUsername
		{
			get { return _domainname + "\\" + _username; }
			set 
			{ 
				String [] split = value.Split('\\');

				if( split.Length == 1 )
				{
					_domainname = ".";
					_username = split[0];
				}
				else if( split.Length == 2 )
				{
					_domainname = split[0];
					_username = split[1];
				}
				else
				{
					throw new ArgumentException("Invalid username");
				}
			}
		}

		public string Username
		{
			get { return _username; }
		}

		public string Domainname
		{
			get { return _domainname; }
		}

		public string Password
		{
			get { return _password; }
			set { _password = value; }
		}

		public UserRole()
		{
			_rolename = null;
			_username  = null;
			_password = null;
		}
	}
} // end namespace
