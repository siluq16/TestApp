using Application.Common.Interfaces.Auth;
using Application.Features.Auth.Dto;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Interfaces;

namespace Application.Features.Auth
{
    public class AuthService : IAuthService
    {
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenGenerator _jwtTokenGenerator;
        private readonly IUserRepository _userRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AuthService(
            IPasswordHasher passwordHasher,
            IJwtTokenGenerator jwtTokenGenerator,
            IUserRepository userRepository,
            IRefreshTokenRepository refreshTokenRepository,
            IUnitOfWork unitOfWork)
        {
            _passwordHasher = passwordHasher;
            _jwtTokenGenerator = jwtTokenGenerator;
            _userRepository = userRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _unitOfWork = unitOfWork;
        }

        private async Task<AuthResponse> CreateAuthResponseAsync(User user)
        {
            var accessToken = _jwtTokenGenerator.GenerateToken(user);
            var refreshTokenString = _jwtTokenGenerator.GenerateRefreshToken();

            var refreshToken = RefreshToken.Create(
                refreshTokenString,
                user.Id,
                DateTime.UtcNow.AddDays(7));

            await _refreshTokenRepository.AddAsync(refreshToken);
            await _unitOfWork.SaveChangesAsync();

            return new AuthResponse
            {
                Token = accessToken,
                RefreshToken = refreshTokenString,
                UserId = user.Id,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role
            };
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            {
                throw new DomainException("Mật khẩu phải có ít nhất 6 ký tự.");
            }

            if (!string.IsNullOrWhiteSpace(request.Username) &&
                await _userRepository.GetByUsernameAsync(request.Username.Trim()) != null)
            {
                throw new ConflictException("Username đã tồn tại.");
            }

            if (!string.IsNullOrWhiteSpace(request.Email) &&
                await _userRepository.GetByEmailAsync(request.Email.Trim()) != null)
            {
                throw new ConflictException("Email đã tồn tại.");
            }

            var passwordHash = _passwordHasher.Hash(request.Password);
            var user = User.Create(request.Username, request.Email, passwordHash, User.DefaultRole);

            await _userRepository.AddAsync(user);
            return await CreateAuthResponseAsync(user);
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                throw new UnauthorizedException("Sai tên đăng nhập hoặc mật khẩu.");
            }

            var user = await _userRepository.GetByUsernameAsync(request.Username.Trim());
            if (user == null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            {
                throw new UnauthorizedException("Sai tên đăng nhập hoặc mật khẩu.");
            }

            return await CreateAuthResponseAsync(user);
        }

        public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request)
        {
            var storedToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken);

            if (storedToken == null || !storedToken.IsActive(DateTime.UtcNow) || storedToken.User == null)
            {
                throw new UnauthorizedException("Refresh token không hợp lệ hoặc đã hết hạn.");
            }

            storedToken.Revoke();
            return await CreateAuthResponseAsync(storedToken.User);
        }

        public async Task LogoutAsync(RefreshTokenRequest request)
        {
            var storedToken = await _refreshTokenRepository.GetByTokenAsync(request.RefreshToken);
            if (storedToken == null || storedToken.IsRevoked)
            {
                return;
            }

            storedToken.Revoke();
            await _unitOfWork.SaveChangesAsync();
        }
    }
}
