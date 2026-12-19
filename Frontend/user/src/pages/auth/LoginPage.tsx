import { ChevronLeft } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import LoginForm from '../../components/auth/LoginForm';
import { useGoogleLogin } from '@react-oauth/google';
import { useState } from 'react';
import LoadingOverlay from '../../components/common/LoadingOverlay';
import { useGoogleAuth } from '../../hooks/mutations/useAuthMutations';
import googleLogo from '../../assets/images/google-logo.svg';
import { setAuthTokens } from '../../utils/authSession';
import { getApiErrorMessage } from '../../types';

export default function LoginPage() {
  const navigate = useNavigate();
  const [error, setError] = useState('');
  
  const googleAuthMutation = useGoogleAuth();
  const isGoogleLoading = googleAuthMutation.isPending;

  const googleLogin = useGoogleLogin({
    onSuccess: async (tokenResponse) => {
      try {
        const data = await googleAuthMutation.mutateAsync(tokenResponse.access_token);
        if (data.token) {
          setAuthTokens(data.token, data.refreshToken);
        }
        navigate('/me'); // Navigate to account or home
      } catch (err: unknown) {
        setError(getApiErrorMessage(err, 'Network error. Please try again.'));
      }
    },
    onError: () => {
      setError('Google Login Failed');
    }
  });
  return (
    <div className="login-container">
      <LoadingOverlay isLoading={isGoogleLoading} text="Đang đăng nhập Google..." />
      {/* Background layer */}
      <div className="bg-curves">
        <div className="bg-curve curve-1"></div>
        <div className="bg-curve curve-2"></div>
        <div className="bg-curve curve-3"></div>
      </div>

      <div className="login-content">
        <header className="login-header">
          <button type="button" aria-label="Quay lại" className="back-btn" onClick={() => navigate(-1)}>
            <ChevronLeft color="#fff" />
          </button>
          <h1>Đăng nhập</h1>
          <div className="header-placeholder"></div>
        </header>

        <main className="login-main">
          <LoginForm />
          
          <div className="signup-link">
            <span>Bạn chưa có tài khoản? </span>
            <Link to="/register">Đăng ký</Link>
          </div>

          {error && <div className="login-error-banner">{error}</div>}

          <button type="button" className="google-btn" onClick={() => googleLogin()}>
            <img src={googleLogo} alt="Google" />
            <span>Google</span>
          </button>
        </main>
      </div>

      <div className="login-banner">
        <p>Nếu bạn là CHỦ SÂN hoặc NHÂN VIÊN, Bấm vào đây để mở ứng dụng SportConnect - Quản lý sân thể thao!</p>
      </div>
    </div>
  );
}
