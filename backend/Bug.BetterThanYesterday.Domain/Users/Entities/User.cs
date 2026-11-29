using Bug.BetterThanYesterday.Domain.Commons;
using Bug.BetterThanYesterday.Domain.Strings;
using Bug.BetterThanYesterday.Domain.Common.ValueObjects;
using Bug.BetterThanYesterday.Domain.Users.ValueObjects;

namespace Bug.BetterThanYesterday.Domain.Users.Entities;

public class User : Entity
{
	public string Name { get; set; }
	public Email Email { get; set; }
	public Photo? Photo { get; set; }
	public string Nickname { get; set; }
	public PhoneNumber PhoneNumber { get; set; }
	public PixKey PixKey { get; set; }
	public string? GoogleSub { get; private set; }
	public TaxIdentification? TaxIdentification { get; private set; }
	public string? PaymentCustomerId { get; private set; }

	private User(
		Guid id,
		string name,
		string email,
		string? photoUrl,
		string nickname,
		string phoneNumber,
		string pixKey,
		string pixKeyType,
		DateTime createdAt,
		string? googleSub = null)
	{
		Id = id;
		Name = name;
		Email = Email.Create(email);
		Photo = photoUrl is null ? null : Photo.Create(photoUrl);
		Nickname = nickname;
		PhoneNumber = PhoneNumber.Create(phoneNumber);
		PixKey = PixKey.Create(pixKey, pixKeyType);
		CreatedAt = createdAt;
		GoogleSub = string.IsNullOrWhiteSpace(googleSub) ? null : googleSub.Trim();
	}

	private User(
		string name,
		string email,
		string? photoUrl,
		string nickname,
		string phoneNumber,
		string pixKey,
		string pixKeyType,
		string? googleSub = null)
		: this(
			id: Guid.NewGuid(),
			name,
			email,
			photoUrl,
			nickname,
			phoneNumber,
			pixKey,
			pixKeyType,
			createdAt: DateTime.Now,
			googleSub: googleSub)
	{
	}

	public static User CreateNew(
		string name,
		string email,
		string? photoUrl,
		string nickname,
		string phoneNumber,
		string pixKey,
		string pixKeyType,
		string? googleSub = null)
	{
		if (string.IsNullOrWhiteSpace(name))
			throw new ArgumentNullException(nameof(name), Messages.EnterUserName);

		if (string.IsNullOrWhiteSpace(email))
			throw new ArgumentNullException(nameof(email), Messages.EnterUserEmail);

		if (string.IsNullOrWhiteSpace(nickname))
			throw new ArgumentNullException(nameof(nickname), Messages.EnterUserNickname);

		if (string.IsNullOrWhiteSpace(phoneNumber))
			throw new ArgumentNullException(nameof(phoneNumber), Messages.EnterUserPhoneNumber);

		if (string.IsNullOrWhiteSpace(pixKey))
			throw new ArgumentNullException(nameof(pixKey), Messages.EnterUserPixKey);

		if (string.IsNullOrWhiteSpace(pixKeyType))
			throw new ArgumentNullException(nameof(pixKeyType), Messages.EnterUserPixKeyType);

		return new User(
			name,
			email,
			photoUrl,
			nickname,
			phoneNumber,
			pixKey,
			pixKeyType,
			googleSub);
	}

	public static User Restore(
		Guid id,
		string name,
		string email,
		string? photoUrl,
		string nickname,
		string phoneNumber,
		string pixKey,
		string pixKeyType,
		DateTime createdAt,
		string? googleSub = null,
		string? taxId = null,
		string? paymentCustomerId = null)
	{
		if (id == Guid.Empty)
			throw new ArgumentNullException(nameof(id), Messages.EnterUserId);

		if (string.IsNullOrWhiteSpace(name))
			throw new ArgumentNullException(nameof(name), Messages.EnterUserName);

		if (string.IsNullOrWhiteSpace(email))
			throw new ArgumentNullException(nameof(email), Messages.EnterUserEmail);

		if (string.IsNullOrWhiteSpace(nickname))
			throw new ArgumentNullException(nameof(nickname), Messages.EnterUserNickname);

		if (string.IsNullOrWhiteSpace(phoneNumber))
			throw new ArgumentNullException(nameof(phoneNumber), Messages.EnterUserPhoneNumber);

		if (string.IsNullOrWhiteSpace(pixKey))
			throw new ArgumentNullException(nameof(pixKey), Messages.EnterUserPixKey);

		if (string.IsNullOrWhiteSpace(pixKeyType))
			throw new ArgumentNullException(nameof(pixKeyType), Messages.EnterUserPixKeyType);

		if (createdAt == DateTime.MinValue)
			throw new ArgumentNullException(nameof(createdAt), Messages.EnterUserCreationDate);

		var user = new User(
			id,
			name,
			email,
			photoUrl,
			nickname,
			phoneNumber,
			pixKey,
			pixKeyType,
			createdAt,
			googleSub);

		if (!string.IsNullOrWhiteSpace(taxId))
			user.AssignTaxIdentification(taxId);

		if (!string.IsNullOrWhiteSpace(paymentCustomerId))
			user.AssignPaymentCustomer(paymentCustomerId);

		return user;
	}

	public void AssignTaxIdentification(string taxId)
	{
		if (!TaxIdentification.TryCreate(taxId, out var taxIdentification, out var errorMessage))
			throw new ArgumentException(errorMessage, nameof(taxId));

		TaxIdentification = taxIdentification;
	}

	public void AssignPaymentCustomer(string paymentCustomerId)
	{
		if (string.IsNullOrWhiteSpace(paymentCustomerId))
			throw new ArgumentException(Messages.EnterPaymentCustomerId, nameof(paymentCustomerId));

		PaymentCustomerId = paymentCustomerId.Trim();
	}

	public void AssignGoogleSub(string googleSub)
	{
		if (string.IsNullOrWhiteSpace(googleSub))
			throw new ArgumentException(Messages.EnterGoogleAccount, nameof(googleSub));

		GoogleSub = googleSub.Trim();
	}

	public void UpdateName(string name)
	{
		if (!string.IsNullOrWhiteSpace(name))
			Name = name;
	}

	public void UpdateEmail(string email)
	{
		if (!string.IsNullOrWhiteSpace(email))
			Email = Email.Create(email);
	}

	public void UpdatePhoto(string photoUrl)
	{
		if (!string.IsNullOrWhiteSpace(photoUrl))
			Photo = Photo.Create(photoUrl);
	}

	public void UpdateNickname(string nickname)
	{
		if (!string.IsNullOrWhiteSpace(nickname))
			Nickname = nickname;
	}

	public void UpdatePhoneNumber(string phoneNumber)
	{
		if (!string.IsNullOrWhiteSpace(phoneNumber))
			PhoneNumber = PhoneNumber.Create(phoneNumber);
	}

	public void UpdatePixKey(string pixKey, string pixKeyType)
	{
		if (!string.IsNullOrWhiteSpace(pixKey) && !string.IsNullOrWhiteSpace(pixKeyType))
			PixKey = PixKey.Create(pixKey, pixKeyType);
	}
}
