import { useState, type FormEvent } from 'react';
import { ChevronLeft, X, Loader2 } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import LoadingOverlay from '../../components/common/LoadingOverlay';
import { useForgotPassword, useResetPassword } from '../../hooks/mutations/useAuthMutations';
import { isValidEmail, isValidPassword } from '../../utils/validation';
import PasswordInput from '../../components/ui/PasswordInput';
import FormError from '../../components/ui/FormError';
import './ForgotPasswordPage.css';

export default function ForgotPasswordPage() {
  const navigate = useNavigate();
  const [step, setStep] = useState<'request' | 'reset'>('request');
  const [email, setEmail] = useState('');
  const [otp, setOtp] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');

  const forgotMutation = useForgotPassword();
  const resetMutation = useResetPassword();
  const isLoading = forgotMutation.isPending || resetMutation.isPending;

  const handleRequestOtp = async (e: FormEvent) => {
    e.preventDefault();
    setMessage('');
    setError('');

    const trimmedEmail = email.trim();
    if (!trimmedEmail) {
      setError('Vui lòng nhập email của bạn');
      return;
    }
    if (!isValidEmail(trimmedEmail)) {
      setError('Email không đúng định dạng');
      return;
    }

    try {
      const data = (await forgotMutation.mutateAsync({ email: trimmedEmail })) as { message?: string };
      setEmail(trimmedEmail);
      setMessage(data?.message || 'Nếu email tồn tại trong hệ thống, mã xác thực đã được gửi vào email của bạn.');
      setStep('reset');
    } catch (err: unknown) {
      const apiErr = err as { response?: { data?: { message?: string } } };
      setError(apiErr.response?.data?.message || 'Có lỗi xảy ra. Vui lòng thử lại!');
    }
  };

  const handleResetPassword = async (e: FormEvent) => {
    e.preventDefault();
    setMessage('');
    setError('');

    const trimmedOtp = otp.trim();
    if (!/^\d{6}$/.test(trimmedOtp)) {
      setError('Mã xác thực (OTP) phải gồm đúng 6 chữ số');
      return;
    }

    if (!isValidPassword(newPassword)) {
      setError('Mật khẩu mới phải có ít nhất 6 ký tự');
      return;
    }

    if (newPassword !== confirmPassword) {
      setError('Mật khẩu xác nhận không khớp');
      return;
    }

    try {
      const data = (await resetMutation.mutateAsync({
        email: email.trim(),
        otp: trimmedOtp,
        newPassword,
      })) as { message?: string };
      setMessage(data?.message || 'Đặt lại mật khẩu thành công!');
      setTimeout(() => navigate('/login'), 2000);
    } catch (err: unknown) {
      const apiErr = err as { response?: { data?: { message?: string } } };
      setError(apiErr.response?.data?.message || 'Mã xác thực không hợp lệ hoặc đã hết hạn.');
    }
  };

  return (
    <div className="forgot-password-container">
      <LoadingOverlay isLoading={isLoading} text="Đang xử lý yêu cầu..." />

      <div className="forgot-password-content">
        <header className="forgot-password-header">
          <button
            type="button"
            className="forgot-password-back-btn"
            onClick={() => navigate(-1)}
            aria-label="Quay lại"
          >
            <ChevronLeft color="#fff" size={24} />
          </button>
          <h1 className="forgot-password-title">Quên mật khẩu</h1>
          <div className="forgot-password-spacer" />
        </header>

        <div className="forgot-password-card">
          {step === 'request' ? (
            <form onSubmit={handleRequestOtp}>
              <p className="forgot-password-desc">
                Nhập email đã đăng ký để nhận mã xác thực (OTP) 6 chữ số đặt lại mật khẩu.
              </p>

              <div className="forgot-password-field">
                <label htmlFor="forgot-email" className="forgot-password-label">
                  Email
                </label>
                <div className="forgot-password-input-box">
                  <input
                    id="forgot-email"
                    type="email"
                    placeholder="Nhập email của bạn"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    className="forgot-password-input"
                  />
                  {email && (
                    <button
                      type="button"
                      className="forgot-password-clear-btn"
                      onClick={() => setEmail('')}
                      aria-label="Xóa email"
                    >
                      <X size={16} color="#9ca3af" />
                    </button>
                  )}
                </div>
              </div>

              <FormError message={error} />
              <FormError message={message} type="success" />

              <button type="submit" className="primary-btn forgot-password-submit-btn" disabled={isLoading}>
                {isLoading ? <Loader2 className="animate-spin" size={20} /> : 'Gửi mã xác thực'}
              </button>
            </form>
          ) : (
            <form onSubmit={handleResetPassword}>
              <p className="forgot-password-desc">
                Nhập mã xác thực 6 chữ số đã được gửi tới <strong>{email}</strong> và đặt mật khẩu mới.
              </p>

              <div className="forgot-password-field">
                <label htmlFor="reset-otp" className="forgot-password-label">
                  Mã xác thực (OTP)
                </label>
                <div className="forgot-password-input-box">
                  <input
                    id="reset-otp"
                    type="text"
                    inputMode="numeric"
                    maxLength={6}
                    placeholder="Nhập 6 chữ số"
                    value={otp}
                    onChange={(e) => setOtp(e.target.value.replace(/\D/g, '').slice(0, 6))}
                    className="forgot-password-input"
                  />
                </div>
              </div>

              <div className="forgot-password-field">
                <label htmlFor="reset-new-password" className="forgot-password-label">
                  Mật khẩu mới
                </label>
                <PasswordInput
                  id="reset-new-password"
                  placeholder="Nhập mật khẩu mới (>= 6 ký tự)"
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                />
              </div>

              <div className="forgot-password-field">
                <label htmlFor="reset-confirm-password" className="forgot-password-label">
                  Xác nhận mật khẩu mới
                </label>
                <PasswordInput
                  id="reset-confirm-password"
                  placeholder="Nhập lại mật khẩu mới"
                  value={confirmPassword}
                  onChange={(e) => setConfirmPassword(e.target.value)}
                />
              </div>

              <FormError message={error} />
              <FormError message={message} type="success" />

              <button type="submit" className="primary-btn forgot-password-submit-btn" disabled={isLoading}>
                {isLoading ? <Loader2 className="animate-spin" size={20} /> : 'Đặt lại mật khẩu'}
              </button>

              <div className="forgot-password-secondary-actions">
                <button
                  type="button"
                  className="forgot-password-link-btn"
                  onClick={() => {
                    setStep('request');
                    setError('');
                    setMessage('');
                  }}
                >
                  Đổi email khác
                </button>
                <button
                  type="button"
                  className="forgot-password-link-btn"
                  disabled={isLoading}
                  onClick={handleRequestOtp}
                >
                  Gửi lại mã OTP
                </button>
              </div>
            </form>
          )}
        </div>

        <div className="forgot-password-support">
          <p className="forgot-password-support-text">
            Bạn gặp vấn đề hoặc cần hỗ trợ? Vui lòng liên hệ với chúng tôi qua Zalo hoặc Fanpage để được hỗ trợ
          </p>
          <div className="forgot-password-support-links">
            <a
              href="https://facebook.com"
              target="_blank"
              rel="noreferrer"
              className="forgot-password-support-btn forgot-password-support-btn--fb"
            >
              <span>f</span> Fanpage
            </a>
            <a
              href="https://zalo.me"
              target="_blank"
              rel="noreferrer"
              className="forgot-password-support-btn forgot-password-support-btn--zalo"
            >
              <span>💬</span> Zalo
            </a>
          </div>
        </div>
      </div>
    </div>
  );
}
