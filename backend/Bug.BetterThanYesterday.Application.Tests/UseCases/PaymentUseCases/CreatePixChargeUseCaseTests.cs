using Bug.BetterThanYesterday.Application.Payments.CreatePixCharge;
using Bug.BetterThanYesterday.Application.SeedWork.UseCaseStructure;
using Bug.BetterThanYesterday.Domain.Payments;
using Bug.BetterThanYesterday.Domain.Penalties;
using Bug.BetterThanYesterday.Domain.Penalties.Entities;
using Bug.BetterThanYesterday.Domain.Penalties.ValueObjects;
using Bug.BetterThanYesterday.Domain.Strings;
using Bug.BetterThanYesterday.Domain.Users;
using Bug.BetterThanYesterday.Domain.Users.Entities;
using Bug.BetterThanYesterday.Domain.Users.ValueObjects;
using Moq;
using Moq.AutoMock;
using Xunit;

namespace Bug.BetterThanYesterday.Application.Tests.UseCases.PaymentUseCases;

public class CreatePixChargeUseCaseTests
{
	private const string ValidCpf = "52998224725";
	private readonly AutoMocker _mocker = new();
	private readonly User _user = BuildUser();
	private readonly Penalty _penalty;
	private PixChargeRequest? _chargeRequest;

	public CreatePixChargeUseCaseTests()
	{
		_penalty = Penalty.CreateNew(Guid.NewGuid(), _user.Id, new DateOnly(2026, 11, 20), 10m);

		_mocker.GetMock<IPenaltyRepository>()
			.Setup(repo => repo.GetByIdAsync(_penalty.Id))
			.ReturnsAsync(_penalty);

		_mocker.GetMock<IUserRepository>()
			.Setup(repo => repo.GetByIdAsync(_user.Id))
			.ReturnsAsync(_user);

		_mocker.GetMock<IPixGateway>()
			.Setup(gateway => gateway.CreateCustomerAsync(It.IsAny<PixCustomer>()))
			.ReturnsAsync("cus_new");

		_mocker.GetMock<IPixGateway>()
			.Setup(gateway => gateway.CreateChargeAsync(It.IsAny<PixChargeRequest>()))
			.Callback((PixChargeRequest request) => _chargeRequest = request)
			.ReturnsAsync(new PixChargeResult("pay_1", "00020126pix", "iVBORw0K", new DateTime(2026, 11, 29, 23, 59, 59)));
	}

	[Fact]
	public async Task Test_CreatePixChargeUseCase_NewCustomerWithCpf_ShouldCreateCustomerAndCharge()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<CreatePixChargeUseCase>();
		var command = BuildCommand(taxId: "529.982.247-25");

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsSuccess());
		Assert.Equal(Messages.PixChargeSuccessfullyCreated, result.GetMessage());

		var data = Assert.IsType<Result<PixChargeModel>>(result).Data;
		Assert.Equal("00020126pix", data.CopyAndPaste);
		Assert.Equal("iVBORw0K", data.QrCodeImageBase64);
		Assert.Equal(10m, data.Amount);

		Assert.Equal(ValidCpf, _user.TaxIdentification?.Value);
		Assert.Equal("cus_new", _user.PaymentCustomerId);
		Assert.NotNull(_chargeRequest);
		Assert.Equal("cus_new", _chargeRequest.CustomerId);
		Assert.Equal(10m, _chargeRequest.Amount);
		Assert.NotEqual(_penalty.Id.ToString("N"), _chargeRequest.Reference);
		Assert.Equal(_chargeRequest.Reference, _penalty.ExternalPaymentId);

		_mocker.GetMock<IPixGateway>().Verify(gateway => gateway.CreateCustomerAsync(
			It.Is<PixCustomer>(customer => customer.TaxId == ValidCpf && customer.UserId == _user.Id)), Times.Once);
		_mocker.GetMock<IUserRepository>().Verify(repo => repo.UpdateAsync(_user), Times.Once);
		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.UpdateAsync(_penalty), Times.Once);
	}

	[Fact]
	public async Task Test_CreatePixChargeUseCase_ExistingCustomer_ShouldReuseCustomer()
	{
		// Arrange
		_user.AssignTaxIdentification(ValidCpf);
		_user.AssignPaymentCustomer("cus_existing");
		var useCase = _mocker.CreateInstance<CreatePixChargeUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand());

		// Assert
		Assert.True(result.IsSuccess());
		Assert.Equal("cus_existing", _chargeRequest?.CustomerId);

		_mocker.GetMock<IPixGateway>().Verify(gateway => gateway.CreateCustomerAsync(It.IsAny<PixCustomer>()), Times.Never);
		_mocker.GetMock<IUserRepository>().Verify(repo => repo.UpdateAsync(It.IsAny<User>()), Times.Never);
	}

	[Fact]
	public async Task Test_CreatePixChargeUseCase_ExistingChargeReference_ShouldReuseReference()
	{
		// Arrange
		_user.AssignPaymentCustomer("cus_existing");
		_penalty.AssignCharge("ref-existing");
		var useCase = _mocker.CreateInstance<CreatePixChargeUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand());

		// Assert
		Assert.True(result.IsSuccess());
		Assert.Equal("ref-existing", _chargeRequest?.Reference);
		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.UpdateAsync(It.IsAny<Penalty>()), Times.Never);
	}

	[Fact]
	public async Task Test_CreatePixChargeUseCase_WithoutCpf_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<CreatePixChargeUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand());

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.EnterCpfToPayWithPix, result.GetMessage());
		AssertNothingWasCharged();
	}

	[Fact]
	public async Task Test_CreatePixChargeUseCase_StoredCpfWithoutCustomer_ShouldCreateCustomerWithoutPrompt()
	{
		// Arrange
		_user.AssignTaxIdentification(ValidCpf);
		var useCase = _mocker.CreateInstance<CreatePixChargeUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand());

		// Assert
		Assert.True(result.IsSuccess());
		Assert.Equal("cus_new", _user.PaymentCustomerId);
		_mocker.GetMock<IPixGateway>().Verify(gateway => gateway.CreateCustomerAsync(
			It.Is<PixCustomer>(customer => customer.TaxId == ValidCpf)), Times.Once);
		_mocker.GetMock<IUserRepository>().Verify(repo => repo.UpdateAsync(_user), Times.Once);
	}

	[Theory]
	[InlineData("1234567890")]
	[InlineData("abc")]
	public async Task Test_CreatePixChargeUseCase_InvalidCpf_ShouldReturnRejected(string taxId)
	{
		// Arrange
		var useCase = _mocker.CreateInstance<CreatePixChargeUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand(taxId));

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.EnterValidTaxIdentification, result.GetMessage());
		Assert.Null(_user.TaxIdentification);
		AssertNothingWasCharged();
	}

	[Fact]
	public async Task Test_CreatePixChargeUseCase_PenaltyFromAnotherChallenge_ShouldReturnNotFound()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<CreatePixChargeUseCase>();
		var command = BuildCommand(ValidCpf, challengeId: Guid.NewGuid());

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.PenaltyNotFound, result.GetMessage());
		Assert.Equal(404, result.GetStatusCode());
		AssertNothingWasCharged();
	}

	[Fact]
	public async Task Test_CreatePixChargeUseCase_PenaltyNotFound_ShouldReturnNotFound()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<CreatePixChargeUseCase>();
		var command = BuildCommand(ValidCpf, penaltyId: Guid.NewGuid());

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.PenaltyNotFound, result.GetMessage());
		Assert.Equal(404, result.GetStatusCode());
		AssertNothingWasCharged();
	}

	[Fact]
	public async Task Test_CreatePixChargeUseCase_PenaltyAlreadyPaid_ShouldReturnRejected()
	{
		// Arrange
		_penalty.MarkAsPaid(PaymentMethod.Manual, Guid.NewGuid());
		var useCase = _mocker.CreateInstance<CreatePixChargeUseCase>();

		// Act
		var result = await useCase.HandleAsync(BuildCommand(ValidCpf));

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.PenaltyAlreadyPaid, result.GetMessage());
		AssertNothingWasCharged();
	}

	[Fact]
	public async Task Test_CreatePixChargeUseCase_PenaltyFromAnotherUser_ShouldReturnRejected()
	{
		// Arrange
		var useCase = _mocker.CreateInstance<CreatePixChargeUseCase>();
		var command = BuildCommand(ValidCpf, userId: Guid.NewGuid());

		// Act
		var result = await useCase.HandleAsync(command);

		// Assert
		Assert.True(result.IsRejected());
		Assert.Equal(Messages.OnlyPenaltyOwnerCanCreatePixCharge, result.GetMessage());
		AssertNothingWasCharged();
	}

	private CreatePixChargeCommand BuildCommand(
		string? taxId = null,
		Guid? challengeId = null,
		Guid? penaltyId = null,
		Guid? userId = null) => new()
	{
		ChallengeId = challengeId ?? _penalty.ChallengeId,
		PenaltyId = penaltyId ?? _penalty.Id,
		UserId = userId ?? _user.Id,
		TaxId = taxId
	};

	private void AssertNothingWasCharged()
	{
		_mocker.GetMock<IPixGateway>().Verify(gateway => gateway.CreateCustomerAsync(It.IsAny<PixCustomer>()), Times.Never);
		_mocker.GetMock<IPixGateway>().Verify(gateway => gateway.CreateChargeAsync(It.IsAny<PixChargeRequest>()), Times.Never);
		_mocker.GetMock<IUserRepository>().Verify(repo => repo.UpdateAsync(It.IsAny<User>()), Times.Never);
		_mocker.GetMock<IPenaltyRepository>().Verify(repo => repo.UpdateAsync(It.IsAny<Penalty>()), Times.Never);
	}

	private static User BuildUser() => User.CreateNew(
		"Jane Doe",
		"jane.doe@email.com",
		null,
		"Jane",
		"11987654321",
		"11987654321",
		nameof(PixKeyType.PhoneNumber));
}
